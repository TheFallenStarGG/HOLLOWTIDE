using System.Collections;
using UnityEngine;

public class AudioDirector : MonoBehaviour
{
    public static AudioDirector I { get; private set; }

    public float Unease;
    public float Intensity = 1f;
    public bool Quiet;
    public float Indoor { get; private set; }
    public bool Ready { get; private set; }

    const int Voices = 24;
    static readonly Vector3 MarshCentre = new Vector3(-96f, 0f, 78f);

    class Voice
    {
        public AudioSource src;
        public AudioLowPassFilter lp;
        public float vol, occlusion;
        public bool spatial, ambient;
    }

    Transform listener;
    AudioSource wind, sea, drone, night, room, frogs;
    AudioLowPassFilter windLp, seaLp;
    Voice[] pool;
    int poolIdx;
    float eventTimer = 8f, hauntTimer = 45f, heartTimer, gustTimer = 6f, indoorTarget, rayTimer, shoreTimer;
    float shoreDist = 60f;
    Vector3 shorePos;
    int lastHaunt = -1;

    public static AudioDirector Create(Transform listener)
    {
        var go = new GameObject("AudioDirector");
        var a = go.AddComponent<AudioDirector>();
        a.listener = listener;
        a.pool = new Voice[Voices];
        for (int i = 0; i < a.pool.Length; i++)
        {
            var g = new GameObject("Sfx" + i);
            g.transform.SetParent(go.transform, false);
            var s = g.AddComponent<AudioSource>();
            s.playOnAwake = false;
            s.rolloffMode = AudioRolloffMode.Linear;
            s.dopplerLevel = 0f;
            var lp = g.AddComponent<AudioLowPassFilter>();
            lp.cutoffFrequency = 22000f;
            a.pool[i] = new Voice { src = s, lp = lp };
        }
        a.StartCoroutine(a.Preload());
        return a;
    }

    void Awake() { I = this; }

    IEnumerator Preload()
    {
        yield return null;
        wind = Loop("Wind", "wind", out windLp); yield return null;
        sea = Loop("Sea", "sea", out seaLp); yield return null;
        drone = Loop("Drone", "drone", out _); yield return null;
        night = Loop("Night", "night", out _); yield return null;
        room = Loop("Room", "room", out _); yield return null;
        frogs = Loop("Frogs", "frogs", out _); yield return null;
        frogs.transform.position = new Vector3(MarshCentre.x, World.H(MarshCentre.x, MarshCentre.z) + 0.5f, MarshCentre.z);
        frogs.spatialBlend = 1f; frogs.spread = 60f; frogs.dopplerLevel = 0f;
        frogs.rolloffMode = AudioRolloffMode.Linear; frogs.minDistance = 8f; frogs.maxDistance = 70f;
        sea.spread = 110f; sea.dopplerLevel = 0f; sea.minDistance = 500f; sea.maxDistance = 1000f;

        string[] first = { "step_gravel", "step_wood", "step_stone", "step_grass", "step_water", "click", "pickup", "paper", "door_open", "door_close", "locked", "creak", "key", "ladder", "knock", "bell" };
        foreach (var k in first)
            for (int v = 0; v < ProcAudio.Count(k); v++)
            {
                ProcAudio.Warm(k, v);
                yield return null;
            }
        Ready = true;

        string[] later = { "gust", "leaves", "branch", "whisper0", "whisper1", "whisper2", "breath", "owl", "drip", "horn", "heart", "gate", "ignite", "snuff", "static", "voice0", "voice1", "voice2", "hum", "book_open", "book_flip", "book_close", "book_paper", "book_tap" };
        foreach (var k in later)
            for (int v = 0; v < ProcAudio.Count(k); v++)
            {
                ProcAudio.Warm(k, v);
                yield return null;
            }
    }

    AudioSource Loop(string name, string clip, out AudioLowPassFilter lp)
    {
        var g = new GameObject(name);
        g.transform.SetParent(transform, false);
        var s = g.AddComponent<AudioSource>();
        s.clip = ProcAudio.Get(clip);
        s.loop = true; s.volume = 0f; s.spatialBlend = 0f; s.playOnAwake = false;
        lp = null;
        if (clip == "wind" || clip == "sea")
        {
            lp = g.AddComponent<AudioLowPassFilter>();
            lp.cutoffFrequency = 22000f;
        }
        s.Play();
        return s;
    }

    Transform Ear
    {
        get
        {
            var cam = Camera.main;
            return cam != null ? cam.transform : listener;
        }
    }

    Voice Next()
    {
        for (int i = 0; i < pool.Length; i++)
        {
            int k = (poolIdx + i) % pool.Length;
            if (!pool[k].src.isPlaying)
            {
                poolIdx = (k + 1) % pool.Length;
                return pool[k];
            }
        }
        var v = pool[poolIdx];
        poolIdx = (poolIdx + 1) % pool.Length;
        return v;
    }

    public static void Play(string key, Vector3 pos, float vol = 1f, float pitch = 1f, float maxDist = 40f)
    {
        if (I == null) return;
        I.Spatial(key, pos, vol, pitch, maxDist, false);
    }

    public static void Play2D(string key, float vol = 1f, float pitch = 1f)
    {
        if (I == null) return;
        var v = I.Next();
        var s = v.src;
        v.spatial = false; v.ambient = false; v.vol = vol;
        v.lp.cutoffFrequency = 22000f;
        s.clip = ProcAudio.Get(key);
        s.volume = vol; s.pitch = pitch; s.spatialBlend = 0f;
        s.Play();
    }

    void Spatial(string key, Vector3 pos, float vol, float pitch, float maxDist, bool ambient)
    {
        var v = Next();
        var s = v.src;
        s.transform.position = pos;
        s.clip = ProcAudio.Get(key);
        s.pitch = pitch;
        s.spatialBlend = 1f; s.spread = 30f; s.minDistance = 3f; s.maxDistance = maxDist;
        v.spatial = true; v.ambient = ambient; v.vol = vol;
        v.occlusion = 0f;
        Transform ear = Ear;
        if (ear != null)
        {
            Vector3 d = pos - ear.position;
            float dist = d.magnitude;
            RaycastHit hit;
            if (dist > 2f && Physics.Raycast(ear.position, d / dist, out hit, dist - 1.2f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
                v.occlusion = 1f;
        }
        Shape(v);
        s.Play();
    }

    void Shape(Voice v)
    {
        Transform ear = Ear;
        float back = 0f;
        if (ear != null)
        {
            Vector3 d = v.src.transform.position - ear.position;
            if (d.sqrMagnitude > 0.01f) back = Mathf.InverseLerp(0.35f, -0.9f, Vector3.Dot(ear.forward, d.normalized));
        }
        float cut = Mathf.Lerp(22000f, 4200f, back);
        if (v.occlusion > 0.5f) cut = Mathf.Min(cut, 1500f);
        v.lp.cutoffFrequency = cut;
        float k = v.ambient ? Mathf.Clamp01(Intensity * 1.2f) * GameSettings.Ambience : 1f;
        v.src.volume = v.vol * k * (v.occlusion > 0.5f ? 0.75f : 1f) * (1f - back * 0.12f);
    }

    void Ambient(string key, Vector3 pos, float vol, float pitch, float maxDist)
    {
        Spatial(key, pos, vol, pitch, maxDist, true);
    }

    void FindShore()
    {
        float best = 160f;
        Vector3 bestPos = shorePos;
        Vector3 p = listener.position;
        for (int a = 0; a < 16; a++)
        {
            float ang = a * Mathf.PI / 8f;
            float sx = Mathf.Sin(ang), sz = Mathf.Cos(ang);
            for (float d = 4f; d < best; d += 5f)
            {
                float x = p.x + sx * d, z = p.z + sz * d;
                if (World.H(x, z) < -0.2f)
                {
                    best = d;
                    bestPos = new Vector3(x, 0.3f, z);
                    break;
                }
            }
        }
        shoreDist = best;
        shorePos = bestPos;
    }

    void Update()
    {
        if (!Ready || listener == null) return;
        float dt = Time.unscaledDeltaTime;
        var gm = GameManager.I;
        bool cine = gm != null && gm.state == GameManager.State.Intro;

        rayTimer -= dt;
        if (rayTimer <= 0f)
        {
            rayTimer = 0.2f;
            RaycastHit hit;
            indoorTarget = !cine && Physics.Raycast(listener.position + Vector3.up * 1.2f, Vector3.up, out hit, 6f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore) ? 1f : 0f;
        }
        Indoor = Mathf.MoveTowards(Indoor, indoorTarget, dt * 0.8f);

        shoreTimer -= dt;
        if (shoreTimer <= 0f)
        {
            shoreTimer = 0.6f;
            FindShore();
        }

        float u = Unease;
        float k = Intensity * GameSettings.Ambience;
        float outside = 1f - Indoor;
        float t = Time.unscaledTime;

        float gust = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.36f, 0.72f, Mathf.PerlinNoise(t * 0.085f, 4.2f)));
        float flutter = 0.85f + 0.3f * Mathf.PerlinNoise(t * 0.7f, 9.1f);
        wind.volume = (0.04f + 0.2f * gust) * flutter * Mathf.Lerp(1f, 0.3f, Indoor) * k;
        wind.pitch = 0.92f + 0.14f * gust;
        wind.panStereo = (Mathf.PerlinNoise(t * 0.05f, 1.3f) - 0.5f) * 0.6f * outside;
        windLp.cutoffFrequency = Mathf.Lerp(22000f, 500f, Indoor);

        float near = Mathf.InverseLerp(90f, 5f, shoreDist);
        sea.spatialBlend = cine ? 0f : 0.75f;
        sea.transform.position = Vector3.Lerp(sea.transform.position, shorePos, Mathf.Clamp01(dt * 1.5f));
        sea.volume = Mathf.Lerp(0.04f, 0.42f, near * near) * Mathf.Lerp(1f, 0.25f, Indoor) * (cine ? 0.3f : 1f) * k;
        seaLp.cutoffFrequency = Mathf.Lerp(Mathf.Lerp(2500f, 22000f, near), 450f, Indoor);

        drone.volume = (Mathf.Max(0f, u - 0.1f) * 0.32f + Indoor * 0.015f) * k;
        drone.pitch = 1f - u * 0.08f;
        night.volume = 0.13f * outside * (1f - gust * 0.6f) * (1f - u) * k;
        room.volume = 0.2f * Indoor * k;
        frogs.volume = cine ? 0f : 0.4f * Mathf.Lerp(1f, 0.15f, Indoor) * (1f - u * 0.8f) * k;

        for (int i = 0; i < pool.Length; i++)
            if (pool[i].spatial && pool[i].src.isPlaying) Shape(pool[i]);

        if (u > 0.5f)
        {
            heartTimer -= dt;
            if (heartTimer <= 0f)
            {
                heartTimer = 60f / (58f + 55f * u);
                Play2D("heart", Mathf.Clamp01((u - 0.45f) * 1.3f), 1f + u * 0.2f);
            }
        }

        if (Quiet)
        {
            eventTimer = Mathf.Max(eventTimer, 6f);
            hauntTimer = Mathf.Max(hauntTimer, 20f);
            return;
        }
        if (AudioListener.pause || Time.timeScale <= 0f) return;
        float gdt = Time.deltaTime;
        int tier = gm != null ? gm.Tier : 0;

        gustTimer -= gdt;
        if (gustTimer <= 0f && gust > 0.6f && Indoor < 0.5f)
        {
            gustTimer = Random.Range(7f, 16f);
            Ambient("gust", Around(9f, 16f, 2f, 5f), Random.Range(0.2f, 0.36f), Random.Range(0.85f, 1.1f), 45f);
            Ambient("leaves", Around(4f, 11f, 1f, 4f), Random.Range(0.14f, 0.28f), Random.Range(0.85f, 1.15f), 30f);
        }

        eventTimer -= gdt;
        if (eventTimer <= 0f)
        {
            eventTimer = Random.Range(10f, 23f) * Mathf.Lerp(1f, 0.6f, u) * Mathf.Lerp(1f, 0.7f, tier / 6f);
            Event(tier);
        }

        if (gm != null && gm.Playing)
        {
            hauntTimer -= gdt;
            if (hauntTimer <= 0f)
            {
                hauntTimer = Random.Range(40f, 95f) * Mathf.Lerp(1f, 0.55f, u) * Mathf.Lerp(1f, 0.75f, tier / 6f);
                if (Random.value < 0.75f) Haunt(tier);
            }
        }
    }

    Vector3 Around(float minD, float maxD, float minH = 0.3f, float maxH = 2f)
    {
        float a = Random.value * Mathf.PI * 2f, d = Random.Range(minD, maxD);
        return listener.position + new Vector3(Mathf.Sin(a) * d, Random.Range(minH, maxH), Mathf.Cos(a) * d);
    }

    Vector3 Behind(float dist, float spread, float height)
    {
        Transform ear = Ear;
        float yaw = (ear.eulerAngles.y + 180f + Random.Range(-spread, spread)) * Mathf.Deg2Rad;
        return ear.position + new Vector3(Mathf.Sin(yaw) * dist, height, Mathf.Cos(yaw) * dist);
    }

    void Event(int tier)
    {
        float r = Random.value;
        if (Indoor < 0.5f)
        {
            if (r < 0.16f) Ambient("bell", Around(40f, 70f, 3f, 8f), 0.45f, Random.Range(0.85f, 1.02f), 130f);
            else if (r < 0.23f) Ambient("horn", Around(55f, 85f, 1f, 4f), 0.55f, Random.Range(0.92f, 1.02f), 160f);
            else if (r < 0.43f) Ambient("owl", Around(18f, 35f, 5f, 9f), 0.45f, Random.Range(0.9f, 1.08f), 75f);
            else if (r < 0.50f && tier >= 2) Ambient("voice" + Random.Range(0, 3), Around(30f, 55f), 0.2f, Random.Range(0.78f, 0.9f), 90f);
            else if (r < 0.60f && tier >= 1) StartCoroutine(Knocks());
            else if (r < 0.80f) Ambient("creak", Around(9f, 18f, 2f, 5f), 0.32f, Random.Range(0.6f, 0.95f), 40f);
            else Ambient("leaves", Around(5f, 12f, 0f, 1.5f), 0.22f, Random.Range(0.8f, 1.2f), 28f);
        }
        else
        {
            if (r < 0.40f) Ambient("creak", Around(4f, 10f, 0f, 3f), 0.38f, Random.Range(0.75f, 1.15f), 30f);
            else if (r < 0.75f) Ambient("drip", Around(2f, 7f, 0f, 1.5f), 0.32f, Random.Range(0.85f, 1.2f), 20f);
            else if (r < 0.88f) StartCoroutine(Knocks());
            else Ambient("gust", Around(6f, 9f, 2f, 4f), 0.18f, Random.Range(0.8f, 1f), 25f);
        }
    }

    void Haunt(int tier)
    {
        bool indoor = Indoor > 0.5f;
        bool tense = tier >= 1 || Unease > 0.25f;
        float[] w = indoor
            ? new float[] { 0f, 2f + Unease * 2f, 2.5f, tense ? 0.7f : 0f, 2f, 1.5f }
            : new float[] { 3f, 1.4f + Unease * 2f, 2.2f, tense ? 0.7f : 0f, 0f, 1f };
        if (lastHaunt >= 0 && lastHaunt < w.Length) w[lastHaunt] *= 0.2f;
        float sum = 0f;
        for (int i = 0; i < w.Length; i++) sum += w[i];
        float roll = Random.value * sum;
        int pick = 0;
        for (; pick < w.Length - 1; pick++)
        {
            roll -= w[pick];
            if (roll < 0f && w[pick] > 0f) break;
        }
        lastHaunt = pick;

        if (pick == 0) StartCoroutine(Snap());
        else if (pick == 1) Ambient("whisper" + Random.Range(0, 3), Behind(Random.Range(1.5f, 3.5f), 110f, Random.Range(-0.3f, 0.3f)), 0.42f, Random.Range(0.85f, 1.1f), 16f);
        else if (pick == 2) StartCoroutine(Stalk(indoor));
        else if (pick == 3) Ambient("breath", Behind(1.1f, 45f, 0f), 0.4f, Random.Range(0.85f, 1f), 10f);
        else if (pick == 4) StartCoroutine(Overhead());
        else Ambient("creak", Behind(Random.Range(4f, 7f), 90f, 0f), 0.55f, Random.Range(0.55f, 0.85f), 28f);
    }

    bool CanHaunt { get { return !Quiet && GameManager.I != null && GameManager.I.Playing; } }

    IEnumerator Snap()
    {
        float a = Random.value * Mathf.PI * 2f, d = Random.Range(7f, 18f);
        Vector3 p = listener.position + new Vector3(Mathf.Sin(a) * d, 0.2f, Mathf.Cos(a) * d);
        p.y = Mathf.Max(World.H(p.x, p.z), listener.position.y - 2f) + 0.2f;
        Ambient("branch", p, 0.75f, Random.Range(0.8f, 1.15f), 45f);
        if (Random.value > 0.35f) yield break;
        yield return new WaitForSeconds(Random.Range(1.8f, 3.5f));
        if (!CanHaunt) yield break;
        Ambient("branch", Vector3.Lerp(p, listener.position, 0.35f), 0.6f, Random.Range(0.85f, 1.2f), 40f);
    }

    IEnumerator Stalk(bool indoor)
    {
        Vector3 from = Behind(Random.Range(9f, 12f), 60f, -1.5f);
        Vector3 to = Vector3.Lerp(from, listener.position, 0.55f);
        int steps = Random.Range(3, 7);
        string key = indoor ? "step_wood" : "step_grass";
        for (int i = 0; i < steps; i++)
        {
            if (!CanHaunt) yield break;
            Ambient(key, Vector3.Lerp(from, to, i / (float)steps), 0.55f, Random.Range(0.75f, 0.92f), 30f);
            yield return new WaitForSeconds(Random.Range(0.55f, 0.75f));
        }
    }

    IEnumerator Overhead()
    {
        Vector3 from = Around(2f, 4f, 3f, 3.5f);
        Vector3 to = listener.position * 2f - from;
        to.y = from.y;
        int steps = Random.Range(4, 8);
        for (int i = 0; i < steps; i++)
        {
            if (!CanHaunt) yield break;
            Ambient("step_wood", Vector3.Lerp(from, to, i / (float)steps), 0.6f, Random.Range(0.62f, 0.75f), 25f);
            yield return new WaitForSeconds(Random.Range(0.6f, 0.85f));
        }
    }

    IEnumerator Knocks()
    {
        Vector3 p = Around(7f, 12f);
        for (int i = 0; i < 3; i++)
        {
            if (Quiet) yield break;
            Ambient("knock", p, 0.45f, Random.Range(0.92f, 0.98f), 35f);
            yield return new WaitForSeconds(0.9f + Random.value * 0.6f);
        }
    }
}
