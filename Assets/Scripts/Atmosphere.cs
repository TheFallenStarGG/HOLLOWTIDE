using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class PhantomLight : MonoBehaviour
{
    public float minDist = 45f, maxDist = 125f;
    Vector3 anchor, baseScale;
    float seen, fade, bob;

    void Start()
    {
        baseScale = transform.localScale;
        bob = Random.value * 6.28f;
        Relocate();
        fade = Random.value;
    }

    void Relocate()
    {
        var cam = Camera.main;
        if (cam == null) return;
        for (int i = 0; i < 16; i++)
        {
            float a = Random.value * Mathf.PI * 2f, d = Random.Range(minDist, maxDist);
            Vector3 p = cam.transform.position + new Vector3(Mathf.Sin(a) * d, 0f, Mathf.Cos(a) * d);
            if (World.H(p.x, p.z) < -1.6f) { anchor = new Vector3(p.x, 0.7f, p.z); return; }
        }
    }

    void Update()
    {
        var cam = Camera.main;
        var gm = GameManager.I;
        if (cam == null || gm == null) return;
        if (!gm.Playing || !gm.GateOpen)
        {
            fade = Mathf.MoveTowards(fade, 0f, Time.deltaTime);
            transform.localScale = baseScale * fade;
            return;
        }
        Vector3 to = anchor - cam.transform.position;
        float ang = Vector3.Angle(cam.transform.forward, to);
        bool looked = ang < 9f;
        if (looked) seen += Time.deltaTime; else seen = Mathf.Max(0f, seen - Time.deltaTime * 0.5f);
        float target = seen > 1.2f ? 0f : 1f;
        fade = Mathf.MoveTowards(fade, target, Time.deltaTime * (target < fade ? 1.2f : 0.3f));
        if (fade <= 0.01f) { Relocate(); seen = 0f; }
        transform.position = anchor + Vector3.up * (Mathf.Sin(Time.time * 0.8f + bob) * 0.15f);
        transform.localScale = baseScale * fade * (0.85f + 0.15f * Mathf.Sin(Time.time * 1.3f + bob));
    }
}

public class TideFigures : MonoBehaviour
{
    public static TideFigures I;

    public class Fig
    {
        public GameObject go;
        public Transform head;
        public Vector3 pos;
        public int tier;
        public bool shown;
    }

    public readonly List<Fig> figs = new List<Fig>();
    int idx;
    float timer;

    void Awake() { I = this; }

    public void Add(GameObject go, Transform head, Vector3 pos, int tier)
    {
        var f = new Fig { go = go, head = head, pos = pos, tier = tier };
        go.transform.position = pos;
        go.SetActive(false);
        figs.Add(f);
    }

    void Update()
    {
        var gm = GameManager.I;
        var cam = Camera.main;
        if (gm == null || cam == null || !gm.Playing || figs.Count == 0) return;
        timer += Time.deltaTime;
        if (timer < 0.25f) return;
        timer = 0f;
        idx = (idx + 1) % figs.Count;
        var f = figs[idx];
        if (f.shown || gm.Tier < f.tier) return;
        float d = Vector3.Distance(cam.transform.position, f.pos);
        if (d < 12f || d > 75f) return;
        if (LookCheck.Seen(cam, f.pos + Vector3.up * 1.2f, 100f)) return;
        f.shown = true;
        f.go.SetActive(true);
        Vector3 dir = cam.transform.position - f.pos; dir.y = 0f;
        if (dir.sqrMagnitude > 0.01f) f.go.transform.rotation = Quaternion.LookRotation(dir);
    }

    public void ShowAll(Vector3 faceTarget)
    {
        foreach (var f in figs)
        {
            f.shown = true;
            f.go.SetActive(true);
            Vector3 dir = faceTarget - f.pos; dir.y = 0f;
            if (dir.sqrMagnitude > 0.01f) f.go.transform.rotation = Quaternion.LookRotation(dir);
            if (f.head != null) f.head.localRotation = Quaternion.Euler(-14f, 0f, 0f);
        }
    }

    public void HideAll(float spread)
    {
        StartCoroutine(Hide(spread));
    }

    IEnumerator Hide(float spread)
    {
        var order = new List<Fig>(figs);
        for (int i = 0; i < order.Count; i++)
        {
            int j = Random.Range(i, order.Count);
            var t = order[i]; order[i] = order[j]; order[j] = t;
        }
        float step = spread / Mathf.Max(1, order.Count);
        for (int i = 0; i < order.Count; i++)
        {
            order[i].go.SetActive(false);
            yield return new WaitForSeconds(step);
        }
    }
}

public class UnseenShift : MonoBehaviour
{
    public Vector3 moveBy, rotateBy;
    public float radius = 14f, minDelay = 4f, duration = 1.6f;
    public string sound;
    bool done;
    float t;
    Vector3 p0;
    Quaternion q0;

    void Start() { p0 = transform.localPosition; q0 = transform.localRotation; }

    void Update()
    {
        if (done) return;
        var gm = GameManager.I;
        var cam = Camera.main;
        if (gm == null || cam == null || !gm.Playing) return;
        if (Vector3.Distance(cam.transform.position, transform.position) > radius) { t = 0f; return; }
        t += Time.deltaTime;
        if (t < minDelay) return;
        if (LookCheck.Seen(cam, transform.position + Vector3.up * 0.4f, 40f, transform)) return;
        done = true;
        StartCoroutine(Go());
    }

    IEnumerator Go()
    {
        if (!string.IsNullOrEmpty(sound)) AudioDirector.Play(sound, transform.position, 0.5f, 1f, 20f);
        Quaternion q1 = q0 * Quaternion.Euler(rotateBy);
        for (float k = 0f; k < 1f; k += Time.deltaTime / duration)
        {
            float s = Mathf.SmoothStep(0f, 1f, k);
            transform.localPosition = p0 + moveBy * s;
            transform.localRotation = Quaternion.Slerp(q0, q1, s);
            yield return null;
        }
        transform.localPosition = p0 + moveBy;
        transform.localRotation = q1;
    }
}

public class Swinger : MonoBehaviour
{
    public float amp = 6f, speed = 0.8f, phase;
    Quaternion baseRot;
    void Awake() { baseRot = transform.localRotation; }
    void Update()
    {
        float s = Time.time * speed + phase;
        transform.localRotation = baseRot * Quaternion.Euler(Mathf.Sin(s) * amp, 0f, Mathf.Cos(s * 0.9f) * amp * 0.7f);
    }
}
