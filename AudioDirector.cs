using System.Collections;
using UnityEngine;

// Mixes the ambience (wind, sea, drones, pads), schedules slow random events (bells, creaks, whispers, knocks)
// and owns a pool of one-shot sources. Everything reacts to two numbers: how enclosed the player is and how uneasy.
public class AudioDirector : MonoBehaviour
{
    public static AudioDirector I { get; private set; }

    public float Unease;          // 0..1, set by GameManager
    public float Intensity = 1f;  // overall ambience multiplier (menus 0.8, finale 0.5)
    public float Indoor { get; private set; }
    public bool Ready { get; private set; }

    Transform listener;
    AudioSource wind, sea, drone, padOut, padIn;
    AudioLowPassFilter windLp, seaLp;
    AudioSource[] pool;
    int poolIdx;
    float eventTimer = 8f, heartTimer, indoorTarget, rayTimer;

    public static AudioDirector Create(Transform listener)
    {
        var go = new GameObject("AudioDirector");
        var a = go.AddComponent<AudioDirector>();
        a.listener = listener;
        a.pool = new AudioSource[14];
        for (int i = 0; i < a.pool.Length; i++)
        {
            var g = new GameObject("Sfx" + i);
            g.transform.SetParent(go.transform, false);
            var s = g.AddComponent<AudioSource>();
            s.playOnAwake = false;
            s.rolloffMode = AudioRolloffMode.Linear;
            s.dopplerLevel = 0f;
            a.pool[i] = s;
        }
        a.StartCoroutine(a.Preload());
        return a;
    }

    void Awake() { I = this; }

    // builds the heavy loops over several frames so the title screen never hitches
    IEnumerator Preload()
    {
        yield return null;
        wind = Loop("Wind", "wind", 0f, out windLp); yield return null;
        sea = Loop("Sea", "sea", 0f, out seaLp); yield return null;
        drone = Loop("Drone", "drone", 0f, out _); yield return null;
        padOut = Loop("PadOut", "padOut", 0f, out _); yield return null;
        padIn = Loop("PadIn", "padIn", 0f, out _); yield return null;
        foreach (var k in new[] { "step_gravel", "step_wood", "step_stone", "step_grass", "step_water", "click", "pickup", "paper", "door_open", "door_close", "locked", "creak", "key" })
        {
            ProcAudio.Get(k);
            yield return null;
        }
        Ready = true;
    }

    AudioSource Loop(string name, string clip, float vol, out AudioLowPassFilter lp)
    {
        var g = new GameObject(name);
        g.transform.SetParent(transform, false);
        var s = g.AddComponent<AudioSource>();
        s.clip = ProcAudio.Get(clip);
        s.loop = true; s.volume = vol; s.spatialBlend = 0f; s.playOnAwake = false;
        lp = null;
        if (clip == "wind" || clip == "sea")
        {
            lp = g.AddComponent<AudioLowPassFilter>();
            lp.cutoffFrequency = 22000f;
        }
        s.Play();
        return s;
    }

    // ------------------------------------------------------------------ one-shots
    public static void Play(string key, Vector3 pos, float vol = 1f, float pitch = 1f, float maxDist = 40f)
    {
        if (I == null) return;
        var s = I.pool[I.poolIdx];
        I.poolIdx = (I.poolIdx + 1) % I.pool.Length;
        s.transform.position = pos;
        s.clip = ProcAudio.Get(key);
        s.volume = vol; s.pitch = pitch;
        s.spatialBlend = 1f; s.minDistance = 3f; s.maxDistance = maxDist;
        s.Play();
    }

    public static void Play2D(string key, float vol = 1f, float pitch = 1f)
    {
        if (I == null) return;
        var s = I.pool[I.poolIdx];
        I.poolIdx = (I.poolIdx + 1) % I.pool.Length;
        s.clip = ProcAudio.Get(key);
        s.volume = vol; s.pitch = pitch; s.spatialBlend = 0f;
        s.Play();
    }

    // ------------------------------------------------------------------ mixing
    void Update()
    {
        if (!Ready || listener == null) return;
        float dt = Time.unscaledDeltaTime;

        // how enclosed is the player? (a roof within a few metres)
        rayTimer -= dt;
        if (rayTimer <= 0f)
        {
            rayTimer = 0.2f;
            RaycastHit hit;
            indoorTarget = Physics.Raycast(listener.position + Vector3.up * 1.2f, Vector3.up, out hit, 6f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore) ? 1f : 0f;
        }
        Indoor = Mathf.MoveTowards(Indoor, indoorTarget, dt * 0.8f);

        float y = listener.position.y;
        float shore = Mathf.InverseLerp(14f, 0.5f, y);
        float u = Unease;
        float k = Intensity;

        wind.volume = Mathf.Lerp(0.5f, 0.1f, Indoor) * k;
        windLp.cutoffFrequency = Mathf.Lerp(22000f, 650f, Indoor);
        sea.volume = Mathf.Lerp(0.18f, 0.6f, shore) * Mathf.Lerp(1f, 0.22f, Indoor) * k;
        seaLp.cutoffFrequency = Mathf.Lerp(22000f, 500f, Indoor);
        drone.volume = (0.06f + u * 0.4f + Indoor * 0.05f) * k;
        drone.pitch = 1f - u * 0.06f;
        padOut.volume = 0.14f * (1f - Indoor) * k;
        padIn.volume = 0.16f * Indoor * k;

        // heartbeat
        if (u > 0.5f)
        {
            heartTimer -= dt;
            if (heartTimer <= 0f)
            {
                heartTimer = 60f / (58f + 55f * u);
                Play2D("heart", Mathf.Clamp01((u - 0.45f) * 1.3f), 1f + u * 0.2f);
            }
        }

        // slow random events
        eventTimer -= dt;
        if (eventTimer <= 0f)
        {
            eventTimer = Random.Range(9f, 20f) * Mathf.Lerp(1f, 0.6f, u);
            Event();
        }
    }

    Vector3 Around(float minD, float maxD)
    {
        float a = Random.value * Mathf.PI * 2f, d = Random.Range(minD, maxD);
        return listener.position + new Vector3(Mathf.Sin(a) * d, Random.Range(-0.5f, 1.5f), Mathf.Cos(a) * d);
    }

    void Event()
    {
        float r = Random.value;
        bool indoor = Indoor > 0.5f;
        if (!indoor)
        {
            if (r < 0.28f) Play("bell", Around(40f, 70f), 0.55f, Random.Range(0.85f, 1.05f), 120f);
            else if (r < 0.38f) Play("horn", Around(50f, 80f), 0.7f, 1f, 150f);
            else if (r < 0.6f && Unease > 0.2f) Play("whisper" + Random.Range(0, 3), Around(3f, 5f), 0.32f, Random.Range(0.9f, 1.1f), 14f);
            else if (r < 0.8f) Play("creak", Around(9f, 18f), 0.4f, Random.Range(0.8f, 1.2f), 40f);
            else Play("drip", Around(4f, 9f), 0.3f, Random.Range(0.8f, 1.2f), 20f);
        }
        else
        {
            if (r < 0.32f) Play("creak", Around(5f, 10f), 0.5f, Random.Range(0.8f, 1.15f), 30f);
            else if (r < 0.55f) StartCoroutine(Knocks());
            else if (r < 0.78f) Play("drip", Around(2f, 7f), 0.35f, Random.Range(0.85f, 1.2f), 20f);
            else if (Unease > 0.15f) Play("whisper" + Random.Range(0, 3), Around(2.5f, 4f), 0.3f, Random.Range(0.9f, 1.1f), 14f);
            else Play("creak", Around(8f, 14f), 0.35f, 0.9f, 30f);
        }
    }

    // three slow knocks from somewhere in the walls
    IEnumerator Knocks()
    {
        Vector3 p = Around(7f, 12f);
        for (int i = 0; i < 3; i++)
        {
            Play("knock", p, 0.6f, 0.95f, 35f);
            yield return new WaitForSeconds(0.9f + Random.value * 0.6f);
        }
    }
}
