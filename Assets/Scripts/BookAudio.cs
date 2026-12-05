using UnityEngine;

public static class BookAudio
{
    static AudioSource src;
    static AudioClip flip, open, close, paper, tap;
    static System.Random rng = new System.Random(11);

    static AudioSource Src()
    {
        if (src == null)
        {
            var go = new GameObject("BookAudio");
            UnityEngine.Object.DontDestroyOnLoad(go);
            src = go.AddComponent<AudioSource>();
            src.playOnAwake = false;
            src.spatialBlend = 0f;
            src.ignoreListenerPause = true;
        }
        return src;
    }

    static float Noise()
    {
        return (float)(rng.NextDouble() * 2.0 - 1.0);
    }

    static AudioClip Make(string name, float seconds, System.Func<int, float, float> fn)
    {
        int rate = 44100;
        int n = Mathf.CeilToInt(seconds * rate);
        var data = new float[n];
        for (int i = 0; i < n; i++) data[i] = Mathf.Clamp(fn(i, i / (float)n), -1f, 1f);
        var clip = AudioClip.Create(name, n, 1, rate, false);
        clip.SetData(data, 0);
        return clip;
    }

    public static void Flip()
    {
        if (flip == null)
        {
            float lp = 0f;
            flip = Make("book_flip", 0.5f, (i, t) =>
            {
                float s = Mathf.Sin(t * Mathf.PI);
                float env = Mathf.Pow(s, 1.4f);
                float a = Mathf.Lerp(0.04f, 0.38f, s);
                lp += a * (Noise() - lp);
                float crack = Mathf.Abs(Noise()) > 0.9993f ? Noise() * 0.9f : 0f;
                return (lp * 2.4f + crack) * env * 0.55f;
            });
        }
        Src().PlayOneShot(flip, 0.8f);
    }

    public static void Open()
    {
        if (open == null)
        {
            float lp = 0f;
            open = Make("book_open", 0.7f, (i, t) =>
            {
                float tt = i / 44100f;
                float thump = Mathf.Sin(2f * Mathf.PI * (62f - 22f * t) * tt) * Mathf.Exp(-tt * 8f);
                lp += 0.18f * (Noise() - lp);
                float rustle = lp * Mathf.Exp(-tt * 5f);
                return thump * 0.9f + rustle * 0.6f;
            });
        }
        Src().PlayOneShot(open, 0.9f);
    }

    public static void Close()
    {
        if (close == null)
        {
            float lp = 0f;
            close = Make("book_close", 0.5f, (i, t) =>
            {
                float tt = i / 44100f;
                float thump = Mathf.Sin(2f * Mathf.PI * (74f - 26f * t) * tt) * Mathf.Exp(-tt * 12f);
                lp += 0.22f * (Noise() - lp);
                float rustle = lp * Mathf.Exp(-tt * 9f);
                return thump * 0.95f + rustle * 0.4f;
            });
        }
        Src().PlayOneShot(close, 0.9f);
    }

    public static void Paper()
    {
        if (paper == null)
        {
            float lp = 0f;
            paper = Make("book_paper", 0.55f, (i, t) =>
            {
                lp += 0.35f * (Noise() - lp);
                float burst = Mathf.PerlinNoise(t * 38f, 3.1f);
                float env = Mathf.Pow(Mathf.Sin(t * Mathf.PI), 0.8f) * Mathf.Clamp01(burst * 1.6f - 0.35f);
                float crack = Mathf.Abs(Noise()) > 0.995f ? Noise() : 0f;
                return (lp * 1.6f + crack * 0.6f) * env * 0.5f;
            });
        }
        Src().PlayOneShot(paper, 0.8f);
    }

    public static void Tap()
    {
        if (tap == null)
        {
            float lp = 0f;
            tap = Make("book_tap", 0.06f, (i, t) =>
            {
                lp += 0.5f * (Noise() - lp);
                return lp * Mathf.Exp(-t * 40f) * 0.7f;
            });
        }
        Src().PlayOneShot(tap, 0.5f);
    }
}
