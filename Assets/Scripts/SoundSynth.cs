using UnityEngine;

public static class SoundSynth
{
    public const int SR = 32000;

    class Rng
    {
        uint s;
        public Rng(int seed) { s = (uint)seed * 2654435761u + 12345u; }
        public float U() { s ^= s << 13; s ^= s >> 17; s ^= s << 5; return (s >> 8) / 16777216f; }
        public float N() { return U() * 2f - 1f; }
        public float R(float a, float b) { return a + (b - a) * U(); }
    }

    class Bq
    {
        float b0, b1, b2, a1, a2, x1, x2, y1, y2;
        public void Set(int type, float f, float q)
        {
            f = Mathf.Clamp(f, 10f, SR * 0.45f);
            float w = 2f * Mathf.PI * f / SR;
            float c = Mathf.Cos(w), al = Mathf.Sin(w) / (2f * q), a0 = 1f + al;
            if (type == 0) { b0 = (1f - c) * 0.5f; b1 = 1f - c; b2 = b0; }
            else if (type == 1) { b0 = (1f + c) * 0.5f; b1 = -(1f + c); b2 = b0; }
            else { b0 = al; b1 = 0f; b2 = -al; }
            b0 /= a0; b1 /= a0; b2 /= a0;
            a1 = -2f * c / a0; a2 = (1f - al) / a0;
        }
        public Bq(int type, float f, float q) { Set(type, f, q); }
        public float P(float x)
        {
            float y = b0 * x + b1 * x1 + b2 * x2 - a1 * y1 - a2 * y2;
            x2 = x1; x1 = x; y2 = y1; y1 = y;
            return y;
        }
    }

    static float[] Buffer(float seconds) { return new float[(int)(SR * seconds)]; }

    static float Sn(float cycles) { return Mathf.Sin(2f * Mathf.PI * (cycles - Mathf.Floor(cycles))); }

    static float Hump(float u) { if (u <= 0f || u >= 1f) return 0f; return Mathf.Sin(Mathf.PI * u); }

    static float[] Norm(float[] d, float peak)
    {
        float mx = 0.0001f;
        for (int i = 0; i < d.Length; i++) mx = Mathf.Max(mx, Mathf.Abs(d[i]));
        float g = peak / mx;
        for (int i = 0; i < d.Length; i++) d[i] *= g;
        return d;
    }

    static float[] Edges(float[] d, float peak)
    {
        int e = SR / 250;
        for (int i = 0; i < e && i < d.Length; i++)
        {
            float k = i / (float)e;
            d[i] *= k;
            d[d.Length - 1 - i] *= k;
        }
        return Norm(d, peak);
    }

    static float[] Loop(float[] d, float fadeSeconds, float peak)
    {
        int fade = (int)(SR * fadeSeconds);
        int len = d.Length - fade;
        float[] o = new float[len];
        for (int i = 0; i < len; i++) o[i] = d[i];
        for (int i = 0; i < fade; i++)
        {
            float k = i / (float)fade;
            o[i] = d[i] * Mathf.Sqrt(k) + d[len + i] * Mathf.Sqrt(1f - k);
        }
        return Norm(o, peak);
    }

    static void Echo(float[] d, float delay, float feedback, float damp)
    {
        int n = (int)(SR * delay);
        if (n < 1) return;
        float lp = 0f;
        for (int i = n; i < d.Length; i++)
        {
            lp += (d[i - n] - lp) * damp;
            d[i] += lp * feedback;
        }
    }

    static void Room(float[] d, float amount)
    {
        Echo(d, 0.0297f, amount, 0.5f);
        Echo(d, 0.0411f, amount * 0.85f, 0.4f);
        Echo(d, 0.0673f, amount * 0.7f, 0.3f);
    }

    static void Mode(float[] d, float at, float f, float amp, float decay)
    {
        int s = (int)(at * SR);
        float w = 2f * Mathf.PI * f / SR;
        float r = Mathf.Exp(-decay / SR);
        float c = 2f * r * Mathf.Cos(w);
        float y1 = r * Mathf.Sin(w), y2 = 0f;
        int len = (int)(SR * Mathf.Min(8f, 7f / decay));
        for (int i = 0; i < len && s + i < d.Length; i++)
        {
            if (s + i >= 0) d[s + i] += y2 * amp;
            float y = c * y1 - r * r * y2;
            y2 = y1; y1 = y;
        }
    }

    static void Burst(float[] d, Rng r, float at, float len, float amp, int type, float f, float q, float attack, float decay)
    {
        int s = (int)(at * SR), n = (int)(len * SR);
        Bq b = new Bq(type, f, q);
        for (int i = 0; i < n && s + i < d.Length; i++)
        {
            float t = i / (float)SR;
            float env = Mathf.Min(1f, t / Mathf.Max(0.0001f, attack)) * Mathf.Exp(-t * decay);
            env *= Mathf.Min(1f, (n - i) / (SR * 0.004f));
            if (s + i >= 0) d[s + i] += b.P(r.N()) * env * amp;
        }
    }

    static void Grains(float[] d, Rng r, float at, float span, int count, float amp, float fLo, float fHi, float q)
    {
        for (int g = 0; g < count; g++)
        {
            float u = r.U();
            float a = amp * r.R(0.15f, 1f) * (0.35f + 0.65f * Hump(u * 0.9f + 0.05f));
            float f = r.R(fLo, fHi);
            float dec = r.R(250f, 900f);
            Burst(d, r, at + u * span, 0.02f, a, 2, f, q, 0.0004f, dec);
        }
    }

    public static int Variants(string key)
    {
        if (key == "step_gravel" || key == "step_wood" || key == "step_stone" || key == "step_grass" || key == "step_water") return 5;
        if (key == "branch" || key == "creak" || key == "knock" || key == "drip") return 4;
        if (key == "owl" || key == "leaves" || key == "gust" || key == "breath") return 3;
        if (key == "click" || key == "paper" || key == "ladder" || key == "book_flip" || key == "book_paper") return 3;
        return 1;
    }

    public static float[] Build(string key, int v)
    {
        if (key == "wind") return Wind();
        if (key == "gust") return Gust(v);
        if (key == "leaves") return Leaves(v);
        if (key == "sea") return Sea();
        if (key == "drone") return Drone();
        if (key == "night") return Night();
        if (key == "room") return RoomTone();
        if (key == "frogs") return Frogs();
        if (key == "step_gravel") return StepGravel(v);
        if (key == "step_wood") return StepWood(v);
        if (key == "step_stone") return StepStone(v);
        if (key == "step_grass") return StepGrass(v);
        if (key == "step_water") return StepWater(v);
        if (key == "creak") return Creak(1.5f, 11 + v * 7, 1f, 24f, 80f);
        if (key == "door_open") return Creak(1.7f, 23, 0.85f, 30f, 110f);
        if (key == "gate") return Creak(2.4f, 37, 2.3f, 45f, 150f);
        if (key == "door_close") return DoorClose();
        if (key == "locked") return Locked();
        if (key == "key") return Keys();
        if (key == "pickup") return Pickup();
        if (key == "paper") return Paper(0.55f, 57 + v, 1f);
        if (key == "ignite") return Ignite();
        if (key == "flame") return Flame();
        if (key == "snuff") return Snuff();
        if (key == "click") return Click(v);
        if (key == "drip") return Drip(v);
        if (key == "bell") return Bell();
        if (key == "horn") return Horn();
        if (key == "whisper0") return Whisper(2.4f, 101);
        if (key == "whisper1") return Whisper(3.0f, 202);
        if (key == "whisper2") return Whisper(1.9f, 303);
        if (key == "voice0") return RadioVoice(5.4f, 11);
        if (key == "voice1") return RadioVoice(5.6f, 22);
        if (key == "voice2") return RadioVoice(5.0f, 33);
        if (key == "heart") return Heart();
        if (key == "knock") return Knock(v);
        if (key == "static") return Static();
        if (key == "ladder") return Ladder(v);
        if (key == "hum") return Hum();
        if (key == "branch") return Branch(v);
        if (key == "owl") return Owl(v);
        if (key == "breath") return Breath(v);
        if (key == "boom") return Boom();
        if (key == "swell") return Swell();
        if (key == "book_flip") return Paper(0.5f, 70 + v, 0.6f);
        if (key == "book_paper") return Paper(0.55f, 80 + v, 1.3f);
        if (key == "book_open") return Book(0.8f, 90, 1f);
        if (key == "book_close") return Book(0.55f, 91, 1.5f);
        if (key == "book_tap") return Tap();
        return Buffer(0.1f);
    }

    static float[] Wind()
    {
        float[] d = Buffer(34f);
        Rng r = new Rng(7);
        Bq body = new Bq(0, 320f, 0.6f);
        Bq air = new Bq(2, 700f, 0.5f);
        Bq hp = new Bq(1, 90f, 0.7f);
        float a = 0f, at = 0f, b = 0f, bt = 0f;
        for (int i = 0; i < d.Length; i++)
        {
            if (i % 24000 == 0) { at = r.U(); bt = r.U(); }
            a += (at - a) * 0.00007f;
            b += (bt - b) * 0.00009f;
            if (i % 64 == 0)
            {
                body.Set(0, 180f + 420f * a, 0.6f);
                air.Set(2, 450f + 900f * b, 0.7f);
            }
            float x = r.N();
            d[i] = hp.P(body.P(x) * (0.35f + a) + air.P(x) * 0.22f * (0.15f + b * b));
        }
        return Loop(d, 4f, 0.6f);
    }

    static float[] Gust(int v)
    {
        float len = 6f + v;
        float[] d = Buffer(len);
        Rng r = new Rng(300 + v);
        Bq bp = new Bq(2, 400f, 1.2f);
        Bq whistle = new Bq(2, 900f, 14f);
        Bq lp = new Bq(0, 1800f, 0.6f);
        for (int i = 0; i < d.Length; i++)
        {
            float u = i / (float)d.Length;
            float e = Mathf.Pow(Hump(u), 2f);
            if (i % 64 == 0)
            {
                bp.Set(2, 250f + 600f * e + 60f * Sn(u * 3f + v), 1.1f);
                whistle.Set(2, 650f + 280f * e + 35f * Sn(u * 7f), 16f);
            }
            float x = r.N();
            d[i] = lp.P(bp.P(x) + whistle.P(x) * 0.35f * e) * e;
        }
        return Edges(d, 0.6f);
    }

    static float[] Leaves(int v)
    {
        float[] d = Buffer(3.2f);
        Rng r = new Rng(320 + v);
        for (int g = 0; g < 420; g++)
        {
            float u = (r.U() + r.U()) * 0.5f;
            float a = Hump(u) * r.R(0.1f, 1f);
            float f = r.R(1800f, 6500f);
            float dec = r.R(120f, 500f);
            Burst(d, r, u * 3f, 0.03f, a, 2, f, 1.4f, 0.002f, dec);
        }
        return Edges(d, 0.55f);
    }

    static float[] Sea()
    {
        float[] d = Buffer(40f);
        Rng r = new Rng(8);
        Bq bed = new Bq(0, 260f, 0.6f);
        for (int i = 0; i < d.Length; i++) d[i] = bed.P(r.N()) * 0.35f;
        float at = 0.5f;
        while (at < 36f)
        {
            float len = r.R(5f, 8f), size = r.R(0.5f, 1f), brk = r.R(1.6f, 2.6f);
            Bq low = new Bq(0, 500f, 0.6f);
            Bq foam = new Bq(2, 2600f, 0.6f);
            int s = (int)(at * SR), n = (int)(len * SR);
            for (int i = 0; i < n; i++)
            {
                float t = i / (float)SR;
                float rise = Mathf.Pow(Mathf.Clamp01(t / brk), 3f);
                float fall = t > brk ? Mathf.Exp(-(t - brk) * 0.9f) : 1f;
                float tail = Mathf.Clamp01((len - t) / 1.5f);
                float crash = t > brk ? Mathf.Min(1f, (t - brk) / 0.12f) * Mathf.Exp(-(t - brk) * 0.75f) : 0f;
                if (i % 64 == 0)
                {
                    low.Set(0, 250f + 900f * rise * fall, 0.6f);
                    foam.Set(2, 3400f - 2000f * Mathf.Clamp01((t - brk) / 4f), 0.6f);
                }
                float x = r.N();
                float fizz = 0.7f + 0.3f * r.U();
                d[(s + i) % d.Length] += (low.P(x) * rise * fall * 1.3f + foam.P(x) * crash * fizz * 0.8f) * size * tail;
            }
            at += r.R(3.2f, 6.5f);
        }
        return Loop(d, 3f, 0.7f);
    }

    static float[] Drone()
    {
        float[] d = Buffer(20f);
        Rng r = new Rng(9);
        Bq a = new Bq(0, 90f, 0.8f);
        Bq b = new Bq(2, 130f, 6f);
        for (int i = 0; i < d.Length; i++)
        {
            float t = i / (float)SR;
            float x = r.N();
            float m = 0.65f + 0.35f * Sn(t / 8f);
            d[i] = a.P(x) * 2.5f * m + b.P(x) * (0.5f + 0.5f * Sn(t / 5.3f)) + 0.04f * Sn(41f * t) * m;
        }
        return Loop(d, 2f, 0.6f);
    }

    static float[] Night()
    {
        float[] d = Buffer(32f);
        Rng r = new Rng(12);
        Bq air = new Bq(0, 1200f, 0.5f);
        Bq hp = new Bq(1, 200f, 0.7f);
        for (int i = 0; i < d.Length; i++) d[i] = hp.P(air.P(r.N())) * 0.02f;
        for (int c = 0; c < 3; c++)
        {
            float f = 3900f + c * 370f + r.R(-90f, 90f);
            float at = r.R(0f, 3f), amp = 0.11f / (1f + c);
            while (at < 28f)
            {
                int chirps = (int)r.R(4f, 14f);
                for (int k = 0; k < chirps && at < 30f; k++)
                {
                    for (int p = 0; p < 3; p++)
                    {
                        int s = (int)((at + p * 0.022f) * SR), n = (int)(SR * 0.016f);
                        for (int i = 0; i < n && s + i < d.Length; i++)
                            d[s + i] += Sn(f * i / SR) * Hump(i / (float)n) * amp;
                    }
                    at += r.R(0.42f, 0.52f);
                }
                at += r.R(2f, 7f);
            }
        }
        return Loop(d, 2f, 0.4f);
    }

    static float[] RoomTone()
    {
        float[] d = Buffer(24f);
        Rng r = new Rng(13);
        Bq low = new Bq(0, 140f, 0.7f);
        Bq draft = new Bq(2, 520f, 7f);
        float a = 0f, at = 0f;
        for (int i = 0; i < d.Length; i++)
        {
            if (i % 40000 == 0) at = r.U();
            a += (at - a) * 0.00005f;
            if (i % 64 == 0) draft.Set(2, 420f + 220f * a, 8f);
            float x = r.N();
            d[i] = low.P(x) * 1.4f + draft.P(x) * a * a * 0.5f;
        }
        return Loop(d, 3f, 0.45f);
    }

    static float[] Frogs()
    {
        float[] d = Buffer(18f);
        Rng r = new Rng(14);
        for (int c = 0; c < 4; c++)
        {
            float pitch = r.R(700f, 1500f), rate = r.R(28f, 46f), amp = r.R(0.3f, 1f);
            float at = r.R(0f, 2f);
            while (at < 16f)
            {
                float len = r.R(0.18f, 0.4f);
                int pulses = (int)(len * rate);
                for (int p = 0; p < pulses; p++)
                {
                    float a = amp * Hump((p + 0.5f) / pulses);
                    Mode(d, at + p / rate, pitch, a, 160f);
                    Mode(d, at + p / rate, pitch * 2.1f, a * 0.35f, 220f);
                }
                at += len + r.R(0.3f, 3.5f);
            }
        }
        Room(d, 0.2f);
        return Loop(d, 1.5f, 0.55f);
    }

    static float[] StepGravel(int v)
    {
        float[] d = Buffer(0.42f);
        Rng r = new Rng(1000 + v);
        Burst(d, r, 0f, 0.09f, 0.7f, 0, 260f, 0.8f, 0.004f, 45f);
        Grains(d, r, 0.005f, 0.12f, 45, 0.9f, 900f, 5200f, 1.6f);
        Grains(d, r, 0.13f, 0.16f, 30, 0.55f, 1400f, 6500f, 1.8f);
        return Edges(d, 0.6f);
    }

    static float[] StepWood(int v)
    {
        float[] d = Buffer(0.45f);
        Rng r = new Rng(1100 + v);
        float p = r.R(0.9f, 1.12f);
        Burst(d, r, 0f, 0.1f, 1.6f, 0, 420f, 0.8f, 0.002f, 55f);
        Mode(d, 0.002f, 96f * p, 0.16f, 28f);
        Mode(d, 0.002f, 187f * p, 0.09f, 38f);
        Mode(d, 0.003f, 342f * p, 0.05f, 55f);
        Mode(d, 0.003f, 611f * p, 0.025f, 80f);
        Burst(d, r, 0.09f, 0.08f, 0.5f, 0, 900f, 0.7f, 0.004f, 60f);
        if (v % 2 == 1) for (int k = 0; k < 7; k++) Mode(d, 0.12f + k * 0.011f, 760f * p + k * 18f, 0.012f, 90f);
        Room(d, 0.18f);
        return Edges(d, 0.65f);
    }

    static float[] StepStone(int v)
    {
        float[] d = Buffer(0.45f);
        Rng r = new Rng(1200 + v);
        Burst(d, r, 0f, 0.05f, 1.2f, 2, r.R(1500f, 2300f), 0.9f, 0.0008f, 110f);
        Burst(d, r, 0f, 0.09f, 1f, 0, 300f, 0.8f, 0.002f, 50f);
        Grains(d, r, 0.02f, 0.14f, 12, 0.35f, 2500f, 6000f, 2f);
        Burst(d, r, 0.085f, 0.04f, 0.5f, 2, 2600f, 1f, 0.001f, 130f);
        Room(d, 0.25f);
        return Edges(d, 0.6f);
    }

    static float[] StepGrass(int v)
    {
        float[] d = Buffer(0.42f);
        Rng r = new Rng(1300 + v);
        Burst(d, r, 0f, 0.14f, 0.8f, 0, 220f, 0.7f, 0.01f, 30f);
        Burst(d, r, 0.01f, 0.3f, 0.25f, 2, r.R(2200f, 3400f), 0.6f, 0.07f, 14f);
        Grains(d, r, 0.02f, 0.25f, 60, 0.3f, 2000f, 7000f, 1.2f);
        return Edges(d, 0.45f);
    }

    static float[] StepWater(int v)
    {
        float[] d = Buffer(0.75f);
        Rng r = new Rng(1400 + v);
        Burst(d, r, 0f, 0.35f, 1f, 2, r.R(700f, 1100f), 0.7f, 0.012f, 12f);
        Burst(d, r, 0.02f, 0.5f, 0.45f, 1, 2400f, 0.7f, 0.03f, 8f);
        for (int k = 0; k < 14; k++)
        {
            float at = r.R(0.03f, 0.45f), f = r.R(350f, 1400f), a = r.R(0.05f, 0.22f);
            int s = (int)(at * SR), n = (int)(SR * 0.045f);
            float ph = 0f;
            for (int i = 0; i < n && s + i < d.Length; i++)
            {
                float u = i / (float)n;
                ph += f * (1f + u * 0.7f) / SR;
                d[s + i] += Sn(ph) * Mathf.Exp(-u * 4f) * Mathf.Min(1f, u * 12f) * a * (1f - u);
            }
        }
        return Edges(d, 0.55f);
    }

    static float[] Creak(float len, int seed, float bright, float rateLo, float rateHi)
    {
        float[] d = Buffer(len + 0.25f);
        Rng r = new Rng(seed);
        Bq a = new Bq(2, 430f * bright * r.R(0.85f, 1.15f), 14f);
        Bq b = new Bq(2, 1050f * bright * r.R(0.85f, 1.15f), 18f);
        Bq c = new Bq(2, 2300f * bright * r.R(0.85f, 1.15f), 20f);
        float next = 0f, rate = r.R(rateLo, rateHi), target = rate, pulse = 0f;
        int n = (int)(len * SR);
        for (int i = 0; i < d.Length; i++)
        {
            if (i % 4800 == 0) target = r.R(rateLo, rateHi);
            rate += (target - rate) * 0.0006f;
            float u = i / (float)n;
            float x = 0f;
            next -= 1f / SR;
            if (next <= 0f && i < n)
            {
                next = r.R(0.85f, 1.15f) / rate;
                pulse = r.R(0.5f, 1f) * Mathf.Pow(Hump(u), 0.6f);
            }
            x = pulse * (0.7f + 0.3f * r.N());
            pulse *= 0.965f;
            d[i] = a.P(x) * 1.4f + b.P(x) + c.P(x) * 0.5f;
        }
        Room(d, 0.22f);
        return Edges(d, 0.55f);
    }

    static float[] DoorClose()
    {
        float[] d = Buffer(1.1f);
        Rng r = new Rng(55);
        Burst(d, r, 0f, 0.25f, 2.2f, 0, 240f, 0.8f, 0.002f, 24f);
        Mode(d, 0f, 62f, 0.25f, 13f);
        Mode(d, 0f, 131f, 0.14f, 18f);
        Mode(d, 0f, 268f, 0.07f, 30f);
        Burst(d, r, 0.075f, 0.03f, 0.7f, 2, 3100f, 2f, 0.0005f, 160f);
        Mode(d, 0.077f, 1730f, 0.035f, 70f);
        Mode(d, 0.077f, 2960f, 0.02f, 90f);
        Grains(d, r, 0.05f, 0.2f, 14, 0.2f, 800f, 3000f, 2f);
        Room(d, 0.32f);
        return Edges(d, 0.75f);
    }

    static float[] Locked()
    {
        float[] d = Buffer(0.8f);
        Rng r = new Rng(56);
        float at = 0.01f;
        for (int k = 0; k < 5; k++)
        {
            float a = r.R(0.5f, 1f);
            Burst(d, r, at, 0.05f, a, 2, 2200f, 1.4f, 0.0006f, 100f);
            Burst(d, r, at, 0.08f, a * 1.4f, 0, 350f, 0.8f, 0.002f, 50f);
            Mode(d, at, r.R(780f, 860f), 0.04f * a, 45f);
            Mode(d, at, r.R(1900f, 2100f), 0.025f * a, 55f);
            at += r.R(0.07f, 0.12f);
        }
        Room(d, 0.2f);
        return Edges(d, 0.6f);
    }

    static float[] Keys()
    {
        float[] d = Buffer(0.9f);
        Rng r = new Rng(66);
        for (int k = 0; k < 11; k++)
        {
            float at = r.R(0f, 0.38f), a = r.R(0.2f, 1f);
            Mode(d, at, r.R(2300f, 2600f), a * 0.3f, 22f);
            Mode(d, at, r.R(3700f, 4300f), a * 0.22f, 30f);
            Mode(d, at, r.R(6100f, 7000f), a * 0.14f, 45f);
            Burst(d, r, at, 0.01f, a * 0.4f, 1, 4000f, 0.7f, 0.0002f, 500f);
        }
        return Edges(d, 0.5f);
    }

    static float[] Pickup()
    {
        float[] d = Buffer(0.5f);
        Rng r = new Rng(67);
        Burst(d, r, 0f, 0.3f, 0.6f, 2, 1400f, 0.7f, 0.06f, 14f);
        Grains(d, r, 0.02f, 0.22f, 35, 0.4f, 1200f, 4500f, 1.3f);
        Mode(d, 0.17f, 1870f, 0.03f, 40f);
        Mode(d, 0.17f, 3120f, 0.018f, 55f);
        Burst(d, r, 0.17f, 0.08f, 0.8f, 0, 420f, 0.8f, 0.002f, 55f);
        return Edges(d, 0.5f);
    }

    static float[] Paper(float len, int seed, float bright)
    {
        float[] d = Buffer(len);
        Rng r = new Rng(seed);
        Bq bp = new Bq(2, 2400f * bright, 0.7f);
        float g = 0f, gt = 0f;
        for (int i = 0; i < d.Length; i++)
        {
            float u = i / (float)d.Length;
            if (i % 420 == 0) gt = r.U() * r.U();
            g += (gt - g) * 0.02f;
            if (i % 64 == 0) bp.Set(2, (1500f + 2600f * u) * bright, 0.7f);
            d[i] = bp.P(r.N()) * g * Mathf.Pow(Hump(u), 0.7f);
        }
        Grains(d, r, len * 0.1f, len * 0.75f, 26, 0.35f, 2000f * bright, 6500f, 2.2f);
        return Edges(d, 0.45f);
    }

    static float[] Ignite()
    {
        float[] d = Buffer(1.5f);
        Rng r = new Rng(58);
        Grains(d, r, 0f, 0.13f, 70, 0.7f, 2500f, 7500f, 1.5f);
        Bq lp = new Bq(0, 600f, 0.7f);
        for (int i = (int)(SR * 0.1f); i < d.Length; i++)
        {
            float t = i / (float)SR - 0.1f;
            if (i % 64 == 0) lp.Set(0, 300f + 3200f * Mathf.Exp(-t * 4f), 0.7f);
            d[i] += lp.P(r.N()) * Mathf.Min(1f, t / 0.07f) * Mathf.Exp(-t * 3.5f) * 1.1f;
        }
        Grains(d, r, 0.3f, 0.9f, 14, 0.25f, 900f, 3500f, 3f);
        return Edges(d, 0.65f);
    }

    static float[] Flame()
    {
        float[] d = Buffer(6f);
        Rng r = new Rng(59);
        Bq lp = new Bq(0, 380f, 0.7f);
        for (int i = 0; i < d.Length; i++) d[i] = lp.P(r.N()) * (0.4f + 0.12f * Sn(i * 3.7f / SR));
        Grains(d, r, 0f, 5.5f, 70, 0.6f, 900f, 5000f, 2.5f);
        return Loop(d, 0.5f, 0.45f);
    }

    static float[] Snuff()
    {
        float[] d = Buffer(0.9f);
        Rng r = new Rng(60);
        Burst(d, r, 0f, 0.25f, 1.6f, 0, 700f, 0.7f, 0.015f, 18f);
        Burst(d, r, 0.08f, 0.75f, 0.25f, 1, 3800f, 0.7f, 0.03f, 6f);
        Grains(d, r, 0.1f, 0.45f, 16, 0.25f, 2500f, 6000f, 2f);
        return Edges(d, 0.5f);
    }

    static float[] Click(int v)
    {
        float[] d = Buffer(0.14f);
        Rng r = new Rng(610 + v);
        float p = r.R(0.9f, 1.1f);
        Burst(d, r, 0.001f, 0.01f, 1f, 2, 3400f * p, 1.2f, 0.0002f, 600f);
        Mode(d, 0.001f, 1450f * p, 0.08f, 140f);
        Mode(d, 0.001f, 2870f * p, 0.05f, 190f);
        Burst(d, r, 0.028f, 0.008f, 0.45f, 2, 2500f * p, 1.5f, 0.0002f, 700f);
        return Edges(d, 0.45f);
    }

    static float[] Drip(int v)
    {
        float[] d = Buffer(1f);
        Rng r = new Rng(620 + v);
        float f = r.R(750f, 1350f);
        int s = (int)(SR * 0.02f), n = (int)(SR * 0.09f);
        float ph = 0f;
        Burst(d, r, 0.012f, 0.012f, 0.3f, 1, 3000f, 0.7f, 0.0002f, 500f);
        for (int i = 0; i < n; i++)
        {
            float t = i / (float)SR;
            ph += f * (1f + t * 9f) / SR;
            d[s + i] += Sn(ph) * Mathf.Exp(-t * 55f) * Mathf.Min(1f, t / 0.002f);
        }
        Echo(d, 0.089f, 0.32f, 0.5f);
        Echo(d, 0.143f, 0.22f, 0.35f);
        return Edges(d, 0.45f);
    }

    static float[] Bell()
    {
        float[] d = Buffer(8f);
        Rng r = new Rng(70);
        float[] ratio = { 0.5f, 1f, 1.183f, 1.506f, 2f, 2.514f, 2.662f, 3.011f, 4.166f, 5.433f };
        float[] amp = { 0.55f, 1f, 0.7f, 0.45f, 0.5f, 0.25f, 0.2f, 0.18f, 0.1f, 0.06f };
        float[] dec = { 0.55f, 0.8f, 1f, 1.3f, 1.6f, 2.2f, 2.5f, 3f, 4f, 5f };
        for (int k = 0; k < 10; k++)
        {
            Mode(d, 0f, 233f * ratio[k], amp[k], dec[k]);
            Mode(d, 0f, 233f * ratio[k] + r.R(0.6f, 1.8f), amp[k] * 0.6f, dec[k] * 1.1f);
        }
        Burst(d, r, 0f, 0.06f, 1.2f, 2, 1700f, 0.8f, 0.001f, 70f);
        Echo(d, 0.31f, 0.25f, 0.25f);
        return Edges(d, 0.65f);
    }

    static float[] Horn()
    {
        float[] d = Buffer(7f);
        Rng r = new Rng(71);
        Bq lp = new Bq(0, 420f, 0.8f);
        Bq body = new Bq(2, 180f, 2f);
        float p1 = 0f, p2 = 0f;
        for (int i = 0; i < d.Length; i++)
        {
            float t = i / (float)SR;
            float f = 82f * (1f - 0.06f * Mathf.Clamp01((t - 2.8f) / 0.8f));
            p1 += f / SR; p2 += f * 1.007f / SR;
            float s = 2f * (p1 - Mathf.Floor(p1)) - 1f + 2f * (p2 - Mathf.Floor(p2)) - 1f + r.N() * 0.15f;
            float env = Mathf.Clamp01(t / 0.35f) * Mathf.Clamp01((3.9f - t) / 0.7f);
            d[i] = (lp.P(s) + body.P(s) * 1.4f) * env;
        }
        Echo(d, 0.43f, 0.38f, 0.2f);
        Echo(d, 0.71f, 0.22f, 0.12f);
        return Edges(d, 0.6f);
    }

    static float[] Whisper(float len, int seed)
    {
        float[] d = Buffer(len + 0.5f);
        Rng r = new Rng(seed);
        float[] v1 = { 730f, 530f, 390f, 570f, 440f, 640f };
        float[] v2 = { 1090f, 1840f, 1990f, 840f, 1020f, 1190f };
        Bq a = new Bq(2, 600f, 7f);
        Bq b = new Bq(2, 1400f, 9f);
        Bq c = new Bq(2, 2700f, 8f);
        float at = 0.08f, f1 = 500f, f2 = 1400f;
        while (at < len - 0.3f)
        {
            if (r.U() < 0.45f)
            {
                float hiss = r.U() < 0.5f ? r.R(5200f, 6800f) : r.R(2400f, 3400f);
                Burst(d, r, at, r.R(0.06f, 0.14f), r.R(0.1f, 0.2f), 2, hiss, 2.5f, 0.02f, 12f);
                at += r.R(0.05f, 0.09f);
            }
            float dur = r.R(0.12f, 0.3f);
            int vi = (int)(r.U() * 5.99f);
            int s = (int)(at * SR), n = (int)(dur * SR);
            for (int i = 0; i < n && s + i < d.Length; i++)
            {
                f1 += (v1[vi] - f1) * 0.002f;
                f2 += (v2[vi] - f2) * 0.0015f;
                if (i % 48 == 0) { a.Set(2, f1, 6f); b.Set(2, f2, 9f); }
                float x = r.N();
                float env = Mathf.Pow(Hump(i / (float)n), 0.8f);
                d[s + i] += (a.P(x) * 1.2f + b.P(x) + c.P(x) * 0.35f) * env;
            }
            at += dur + r.R(0f, 0.12f) + (r.U() < 0.15f ? 0.25f : 0f);
        }
        Room(d, 0.2f);
        return Edges(d, 0.5f);
    }

    static float[] RadioVoice(float len, int seed)
    {
        float[] d = Buffer(len);
        Rng r = new Rng(seed);
        float[] v1 = { 730f, 530f, 390f, 570f, 440f, 640f };
        float[] v2 = { 1090f, 1840f, 1990f, 840f, 1020f, 1190f };
        Bq a = new Bq(2, 600f, 6f);
        Bq b = new Bq(2, 1400f, 9f);
        float at = 0.15f, f1 = 500f, f2 = 1400f, ph = 0f;
        float basePitch = r.R(100f, 125f);
        while (at < len - 0.4f)
        {
            float dur = r.R(0.1f, 0.26f);
            int vi = (int)(r.U() * 5.99f);
            float pitch = basePitch * r.R(0.88f, 1.18f);
            int s = (int)(at * SR), n = (int)(dur * SR);
            for (int i = 0; i < n && s + i < d.Length; i++)
            {
                f1 += (v1[vi] - f1) * 0.003f;
                f2 += (v2[vi] - f2) * 0.002f;
                if (i % 48 == 0) { a.Set(2, f1, 6f); b.Set(2, f2, 9f); }
                ph += pitch * (1f + 0.02f * Sn(i * 5.5f / SR)) / SR;
                if (ph >= 1f) ph -= 1f;
                float glottal = ph < 0.6f ? Mathf.Sin(Mathf.PI * ph / 0.6f) - 0.38f : -0.38f;
                float x = glottal + r.N() * 0.08f;
                float env = Mathf.Pow(Hump(i / (float)n), 0.6f);
                d[s + i] += (a.P(x) + b.P(x) * 0.8f) * env;
            }
            at += dur + r.R(0.01f, 0.09f) + (r.U() < 0.12f ? 0.35f : 0f);
        }
        Norm(d, 1f);
        Bq hp = new Bq(1, 420f, 0.8f);
        Bq lp = new Bq(0, 2600f, 0.9f);
        float fade = 1f;
        for (int i = 0; i < d.Length; i++)
        {
            if (i % 3200 == 0) fade = r.U() < 0.1f ? 0.2f : r.R(0.7f, 1f);
            float x = Mathf.Clamp(d[i] * 2.2f, -0.8f, 0.8f) * fade + r.N() * 0.07f;
            d[i] = lp.P(hp.P(x));
        }
        return Edges(d, 0.55f);
    }

    static float[] Heart()
    {
        float[] d = Buffer(1f);
        Rng r = new Rng(62);
        Burst(d, r, 0.01f, 0.18f, 2f, 0, 85f, 0.8f, 0.012f, 26f);
        Mode(d, 0.01f, 48f, 0.3f, 20f);
        Burst(d, r, 0.3f, 0.15f, 1.3f, 0, 110f, 0.8f, 0.008f, 34f);
        Mode(d, 0.3f, 58f, 0.18f, 27f);
        return Edges(d, 0.85f);
    }

    static float[] Knock(int v)
    {
        float[] d = Buffer(0.8f);
        Rng r = new Rng(630 + v);
        float p = r.R(0.9f, 1.1f);
        Burst(d, r, 0.002f, 0.02f, 0.9f, 2, 1500f * p, 0.8f, 0.0003f, 260f);
        Burst(d, r, 0.002f, 0.12f, 1.8f, 0, 500f * p, 0.8f, 0.001f, 55f);
        Mode(d, 0.002f, 132f * p, 0.22f, 26f);
        Mode(d, 0.002f, 247f * p, 0.14f, 34f);
        Mode(d, 0.002f, 418f * p, 0.08f, 48f);
        Mode(d, 0.002f, 795f * p, 0.03f, 75f);
        Room(d, 0.3f);
        return Edges(d, 0.75f);
    }

    static float[] Static()
    {
        float[] d = Buffer(9f);
        Rng r = new Rng(64);
        Bq hp = new Bq(1, 500f, 0.7f);
        Bq lp = new Bq(0, 4200f, 0.7f);
        float ck = 0f, wp = 0f, g = 1f, gt = 1f;
        for (int i = 0; i < d.Length; i++)
        {
            float t = i / (float)SR;
            if (i % 2600 == 0) gt = r.R(0.45f, 1f);
            g += (gt - g) * 0.003f;
            if (r.U() > 0.9996f) ck = r.R(0.5f, 2.2f);
            ck *= 0.985f;
            wp += (1100f + 500f * Sn(t / 4.1f) + 140f * Sn(t / 1.3f)) / SR;
            float x = r.N() * (0.3f * g + ck);
            d[i] = lp.P(hp.P(x)) + Sn(wp) * 0.02f * (0.5f + 0.5f * Sn(t / 2.7f));
        }
        return Loop(d, 0.5f, 0.45f);
    }

    static float[] Ladder(int v)
    {
        float[] d = Buffer(1.2f);
        Rng r = new Rng(650 + v);
        for (int k = 0; k < 3; k++)
        {
            float at = k * 0.23f + r.R(0f, 0.03f), p = r.R(0.9f, 1.15f);
            Burst(d, r, at, 0.08f, 1f, 0, 900f, 0.8f, 0.001f, 60f);
            Mode(d, at, 210f * p, 0.12f, 30f);
            Mode(d, at, 540f * p, 0.06f, 40f);
            Mode(d, at, 1370f * p, 0.02f, 50f);
            for (int j = 0; j < 5; j++) Mode(d, at + 0.05f + j * 0.012f, 690f * p + j * 25f, 0.012f, 80f);
        }
        Room(d, 0.25f);
        return Edges(d, 0.55f);
    }

    static float[] Hum()
    {
        float[] d = Buffer(9f);
        Rng r = new Rng(72);
        Bq buzz = new Bq(2, 1500f, 3f);
        Bq low = new Bq(0, 260f, 0.7f);
        for (int i = 0; i < d.Length; i++)
        {
            float t = i / (float)SR;
            float mains = Sn(50f * t) * 0.4f + Sn(100f * t) * 0.6f + Sn(150f * t) * 0.18f + Sn(200f * t) * 0.12f + Sn(300f * t) * 0.05f;
            float gate = Mathf.Pow(Mathf.Abs(Sn(50f * t)), 12f);
            float x = r.N();
            d[i] = mains * (0.9f + 0.1f * Sn(t / 3f)) + buzz.P(x) * gate * 0.35f + low.P(x) * 0.5f;
        }
        return Loop(d, 1f, 0.6f);
    }

    static float[] Branch(int v)
    {
        float[] d = Buffer(1.4f);
        Rng r = new Rng(700 + v);
        float at = 0.02f;
        int cracks = v == 0 ? 1 : (v == 1 ? 2 : 3);
        for (int k = 0; k < cracks; k++)
        {
            float a = k == 0 ? 1f : r.R(0.35f, 0.7f), p = r.R(0.8f, 1.25f);
            Burst(d, r, at, 0.012f, 2.4f * a, 1, 900f, 0.7f, 0.0001f, 420f);
            Burst(d, r, at, 0.08f, 2f * a, 2, 1800f * p, 0.9f, 0.0004f, 75f);
            Mode(d, at, 310f * p, 0.2f * a, 60f);
            Mode(d, at, 720f * p, 0.14f * a, 80f);
            Mode(d, at, 1640f * p, 0.08f * a, 110f);
            Grains(d, r, at + 0.005f, 0.09f, 18, 0.6f * a, 1500f, 6000f, 2f);
            at += r.R(0.06f, 0.2f);
        }
        Grains(d, r, at, 0.35f, 20, 0.14f, 2000f, 6000f, 1.5f);
        Echo(d, 0.127f, 0.2f, 0.35f);
        Echo(d, 0.233f, 0.12f, 0.25f);
        return Edges(d, 0.8f);
    }

    static float[] Owl(int v)
    {
        float[] d = Buffer(4f);
        Rng r = new Rng(720 + v);
        float f = 360f + v * 35f;
        float[] at = { 0.1f, 1.05f, 1.45f, 1.8f };
        float[] len = { 0.55f, 0.18f, 0.14f, 0.7f };
        for (int k = 0; k < 4; k++)
        {
            int s = (int)(at[k] * SR), n = (int)(len[k] * SR);
            float ph = 0f;
            Bq br = new Bq(2, f * 1.6f, 3f);
            for (int i = 0; i < n; i++)
            {
                float u = i / (float)n;
                float vib = k == 3 ? 0.025f * Sn(u * 7f) : 0f;
                ph += f * (1f + 0.05f * Hump(u) - 0.06f * u + vib) / SR;
                float env = Mathf.Pow(Hump(u), 0.6f);
                d[s + i] += (Sn(ph) + 0.12f * Sn(ph * 2f) + 0.04f * Sn(ph * 3f) + br.P(r.N()) * 0.5f) * env;
            }
        }
        Echo(d, 0.19f, 0.3f, 0.3f);
        Echo(d, 0.37f, 0.18f, 0.2f);
        return Edges(d, 0.5f);
    }

    static float[] Breath(int v)
    {
        float[] d = Buffer(3f);
        Rng r = new Rng(740 + v);
        Bq a = new Bq(2, 900f, 2.5f);
        Bq b = new Bq(2, 2300f, 3f);
        Bq lp = new Bq(0, 500f, 0.8f);
        for (int i = 0; i < d.Length; i++)
        {
            float t = i / (float)SR;
            float inh = Hump((t - 0.1f) / 0.9f), exh = Hump((t - 1.3f) / 1.5f);
            if (i % 64 == 0)
            {
                a.Set(2, exh > 0f ? 700f - 250f * (t - 1.3f) / 1.5f + v * 40f : 1100f + v * 60f, 2.5f);
            }
            float x = r.N();
            float rattle = 0.75f + 0.25f * Sn(t * (22f + v * 3f));
            d[i] = a.P(x) * (inh * 0.6f + exh) + b.P(x) * inh * 0.35f + lp.P(x) * exh * exh * rattle * 0.8f;
        }
        return Edges(d, 0.5f);
    }

    static float[] Boom()
    {
        float[] d = Buffer(4.5f);
        Rng r = new Rng(91);
        Burst(d, r, 0f, 1.6f, 3f, 0, 160f, 0.8f, 0.004f, 3.2f);
        Burst(d, r, 0f, 0.25f, 1f, 0, 1100f, 0.7f, 0.002f, 18f);
        float ph = 0f;
        for (int i = 0; i < d.Length; i++)
        {
            float t = i / (float)SR;
            ph += (27f + 30f * Mathf.Exp(-t * 2.2f)) / SR;
            d[i] += Sn(ph) * Mathf.Exp(-t * 1.2f) * Mathf.Min(1f, t / 0.008f) * 0.8f;
        }
        Echo(d, 0.19f, 0.35f, 0.12f);
        Echo(d, 0.33f, 0.25f, 0.08f);
        return Edges(d, 0.9f);
    }

    static float[] Swell()
    {
        float[] d = Buffer(9f);
        Rng r = new Rng(92);
        float[] fr = { 196f, 208f, 311f, 466f, 494f };
        Bq[] bank = { new Bq(2, 196f, 35f), new Bq(2, 208f, 35f), new Bq(2, 311f, 40f), new Bq(2, 466f, 45f), new Bq(2, 494f, 45f) };
        Bq rumble = new Bq(0, 110f, 0.8f);
        for (int i = 0; i < d.Length; i++)
        {
            float t = i / (float)SR;
            float env = t < 6.2f ? Mathf.Pow(t / 6.2f, 2.2f) : Mathf.Exp(-(t - 6.2f) * 1.6f);
            float x = r.N();
            float s = rumble.P(x) * 1.6f;
            for (int k = 0; k < 5; k++)
            {
                if (i % 128 == 0) bank[k].Set(2, fr[k] * (1f + 0.012f * Sn(t * (0.13f + k * 0.05f)) + 0.04f * t / 9f), 38f);
                s += bank[k].P(x) * (1.6f - k * 0.2f) * (0.7f + 0.3f * Sn(t * (0.7f + k * 0.31f)));
            }
            d[i] = s * env;
        }
        return Edges(d, 0.7f);
    }

    static float[] Book(float len, int seed, float weight)
    {
        float[] d = Buffer(len);
        Rng r = new Rng(seed);
        float thud = weight > 1.2f ? 0.01f : 0.04f;
        Burst(d, r, thud, 0.2f, 1.4f * weight, 0, 300f, 0.8f, 0.004f, 30f);
        Mode(d, thud, 78f, 0.08f * weight, 28f);
        Burst(d, r, 0f, len * 0.7f, 0.25f, 2, 1800f, 0.7f, 0.05f, 7f);
        Grains(d, r, 0.02f, len * 0.6f, 22, 0.25f, 900f, 4000f, 2f);
        return Edges(d, 0.6f);
    }

    static float[] Tap()
    {
        float[] d = Buffer(0.09f);
        Rng r = new Rng(93);
        Burst(d, r, 0.001f, 0.03f, 1f, 0, 1800f, 0.8f, 0.0008f, 160f);
        return Edges(d, 0.4f);
    }
}
