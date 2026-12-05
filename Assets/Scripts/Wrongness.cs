using System.Collections;
using UnityEngine;

public static class LookCheck
{
    public static bool Seen(Camera cam, Vector3 p, float maxDist, Transform ignore = null)
    {
        if (cam == null) return false;
        Vector3 vp = cam.WorldToViewportPoint(p);
        if (vp.z < 0.1f || vp.z > maxDist || vp.x < -0.05f || vp.x > 1.05f || vp.y < -0.05f || vp.y > 1.05f) return false;
        RaycastHit hit;
        if (Physics.Linecast(cam.transform.position, p, out hit, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
        {
            if (ignore != null && hit.transform.IsChildOf(ignore)) return true;
            return false;
        }
        return true;
    }
}

public class Billboard : MonoBehaviour
{
    void LateUpdate()
    {
        var c = Camera.main;
        if (c != null) transform.rotation = c.transform.rotation;
    }
}

public class Pulse : MonoBehaviour
{
    public float speed = 1.6f, min = 0.7f, max = 1.15f;
    Vector3 baseScale;
    float phase;
    void Awake() { baseScale = transform.localScale; phase = Random.value * 6.28f; }
    void Update()
    {
        float k = Mathf.Lerp(min, max, 0.5f + 0.5f * Mathf.Sin(Time.time * speed + phase));
        transform.localScale = baseScale * k;
    }
}

public class Flicker : MonoBehaviour
{
    public Light target;
    public float baseIntensity = 1.6f, amount = 0.3f, speed = 7f;
    float seed;
    void Awake() { seed = Random.value * 100f; }
    void Update()
    {
        if (target == null) return;
        float n = Mathf.PerlinNoise(Time.time * speed, seed);
        float n2 = Mathf.PerlinNoise(Time.time * speed * 2.7f, seed + 9f);
        target.intensity = baseIntensity * (1f - amount + amount * (n * 1.4f + n2 * 0.6f));
    }
}

public class Watcher : MonoBehaviour, IPersist
{
    public Vector3[] points;
    public int index;
    public float moveDelay = 3.5f, minPlayerDist = 6f;
    float hidden;

    void Update()
    {
        var gm = GameManager.I;
        if (gm == null || !gm.Playing || !gm.WatchersActive || points == null) return;
        var cam = Camera.main;
        Vector3 pos = transform.position;
        bool seen = LookCheck.Seen(cam, pos + Vector3.up * 1.5f, 80f, transform) || LookCheck.Seen(cam, pos + Vector3.up * 0.7f, 80f, transform);
        float dist = Vector3.Distance(cam.transform.position, pos);
        if (seen)
        {
            hidden = 0f;
            if (dist < 11f) gm.player.AddUneaseRate(0.035f);
            return;
        }
        Vector3 to = cam.transform.position - pos; to.y = 0f;
        if (to.sqrMagnitude > 0.01f)
            transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(to), Time.deltaTime * 1.5f);
        hidden += Time.deltaTime;
        if (hidden > moveDelay && index < points.Length - 1)
        {
            Vector3 next = points[index + 1];
            if (Vector3.Distance(cam.transform.position, next) > minPlayerDist)
            {
                index++;
                transform.position = next;
                hidden = 0f;
                if (dist < 35f) AudioDirector.Play("step_grass", next, 0.25f, 0.7f, 25f);
            }
        }
    }

    public string PersistCapture() { return index.ToString(); }

    public void PersistRestore(string data)
    {
        int n;
        if (points == null || points.Length == 0 || !int.TryParse(data, out n)) return;
        index = Mathf.Clamp(n, 0, points.Length - 1);
        transform.position = points[index];
    }
}

public class ChairTurner : MonoBehaviour, IPersist
{
    public Transform[] chairs;
    public Vector3 faceTarget;
    bool done;
    public void Turn()
    {
        if (done) return;
        done = true;
        StartCoroutine(Run());
    }
    IEnumerator Run()
    {
        var start = new Quaternion[chairs.Length];
        var end = new Quaternion[chairs.Length];
        for (int i = 0; i < chairs.Length; i++)
        {
            start[i] = chairs[i].rotation;
            Vector3 d = faceTarget - chairs[i].position; d.y = 0f;
            end[i] = Quaternion.LookRotation(d);
        }
        AudioDirector.Play("creak", chairs[0].position, 0.35f, 0.7f, 25f);
        for (float t = 0f; t < 1f; t += Time.deltaTime / 2.2f)
        {
            for (int i = 0; i < chairs.Length; i++) chairs[i].rotation = Quaternion.Slerp(start[i], end[i], Mathf.SmoothStep(0f, 1f, t));
            yield return null;
        }
        for (int i = 0; i < chairs.Length; i++) chairs[i].rotation = end[i];
    }

    public string PersistCapture() { return done ? "1" : "0"; }

    public void PersistRestore(string data)
    {
        if (data != "1" || chairs == null) return;
        done = true;
        for (int i = 0; i < chairs.Length; i++)
        {
            if (chairs[i] == null) continue;
            Vector3 d = faceTarget - chairs[i].position; d.y = 0f;
            if (d.sqrMagnitude > 0.0001f) chairs[i].rotation = Quaternion.LookRotation(d);
        }
    }
}

public class DoorCloser : MonoBehaviour
{
    public Door door;
    public float delay = 6f;
    float t;
    void Update()
    {
        var gm = GameManager.I;
        if (gm == null || !gm.Playing || door == null || !door.open) { t = 0f; return; }
        var cam = Camera.main;
        float dist = Vector3.Distance(cam.transform.position, door.transform.position);
        bool seen = LookCheck.Seen(cam, door.transform.position + Vector3.up, 60f);
        if (seen || dist < 5f) { t = 0f; return; }
        t += Time.deltaTime;
        if (t > delay) { door.SetOpen(false, false); t = 0f; }
    }
}

public class Rocker : MonoBehaviour, IPersist
{
    public bool active;
    float amp;
    Quaternion baseRot;
    void Awake() { baseRot = transform.localRotation; }
    void Update()
    {
        var cam = Camera.main;
        bool seen = cam != null && LookCheck.Seen(cam, transform.position + Vector3.up * 0.4f, 25f);
        float target = (active && !seen) ? 1f : 0f;
        amp = Mathf.MoveTowards(amp, target, Time.deltaTime * (target > amp ? 0.5f : 3f));
        transform.localRotation = baseRot * Quaternion.Euler(Mathf.Sin(Time.time * 2.3f) * 11f * amp, 0f, 0f);
    }

    public string PersistCapture() { return active ? "1" : "0"; }

    public void PersistRestore(string data) { active = data == "1"; }
}

public class FootprintTrail : MonoBehaviour, IPersist
{
    public Transform[] prints;
    bool started;
    void Awake() { }
    public void Reveal()
    {
        if (started) return;
        started = true;
        StartCoroutine(Run());
    }
    IEnumerator Run()
    {
        foreach (var p in prints) p.gameObject.SetActive(false);
        for (int i = 0; i < prints.Length; i++)
        {
            prints[i].gameObject.SetActive(true);
            yield return new WaitForSeconds(0.45f);
        }
    }

    public string PersistCapture() { return started ? "1" : "0"; }

    public void PersistRestore(string data)
    {
        if (data != "1" || prints == null) return;
        started = true;
        foreach (var p in prints) if (p != null) p.gameObject.SetActive(true);
    }
}

public class Drowned : MonoBehaviour
{
    public Transform head;
    public GameObject glint;
    public Vector3 restPos;
    public Vector3 towerPos;
    public float bearing;
    bool shown, sunk;
    float tilt;
    Vector3 hidePos;
    void Awake() { }
    public void Setup(Vector3 rest, Vector3 tower)
    {
        restPos = rest; towerPos = tower;
        hidePos = rest + Vector3.down * 3f;
        transform.position = hidePos;
        gameObject.SetActive(false);
    }
    public void Reveal(float delay) { if (!shown) { shown = true; gameObject.SetActive(true); StartCoroutine(Rise(delay)); } }
    IEnumerator Rise(float delay)
    {
        yield return new WaitForSeconds(delay);
        Vector3 d = towerPos - restPos; d.y = 0f;
        Quaternion face = Quaternion.LookRotation(d);
        transform.rotation = face;
        if (glint != null) glint.SetActive(true);
        for (float t = 0f; t < 1f; t += Time.deltaTime / 5f)
        {
            transform.position = Vector3.Lerp(hidePos, restPos, Mathf.SmoothStep(0f, 1f, t));
            yield return null;
        }
        transform.position = restPos;
        yield return new WaitForSeconds(2.5f + Random.value * 2f);
        for (float t = 0f; t < 1f; t += Time.deltaTime / 4f)
        {
            tilt = Mathf.SmoothStep(0f, 38f, t);
            if (head != null) head.localRotation = Quaternion.Euler(tilt, 0f, 0f);
            yield return null;
        }
        tilt = 38f;
    }
    public void LookUp(float delay)
    {
        if (!gameObject.activeInHierarchy || sunk) return;
        StartCoroutine(Look(delay));
    }
    IEnumerator Look(float delay)
    {
        yield return new WaitForSeconds(delay);
        float from = tilt;
        for (float t = 0f; t < 1f; t += Time.deltaTime / 3.5f)
        {
            tilt = Mathf.Lerp(from, -26f, Mathf.SmoothStep(0f, 1f, t));
            if (head != null) head.localRotation = Quaternion.Euler(tilt, 0f, 0f);
            yield return null;
        }
    }
    public void Sink(float delay)
    {
        if (sunk || !gameObject.activeInHierarchy) return;
        sunk = true;
        StartCoroutine(SinkRoutine(delay));
    }
    IEnumerator SinkRoutine(float delay)
    {
        yield return new WaitForSeconds(delay);
        if (glint != null) glint.SetActive(false);
        Vector3 from = transform.position;
        for (float t = 0f; t < 1f; t += Time.deltaTime / 4.5f)
        {
            transform.position = Vector3.Lerp(from, hidePos, Mathf.SmoothStep(0f, 1f, t));
            yield return null;
        }
        gameObject.SetActive(false);
    }
}
