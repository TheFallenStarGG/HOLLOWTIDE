using System.Collections;
using UnityEngine;

public class Barricade : Interactable, IPersist
{
    public GameObject[] planks;

    public override string GetPrompt()
    {
        return GameManager.I.HasItem("crowbar") ? "PRY OFF THE BOARDS" : "NAILED SHUT";
    }

    public override void Interact()
    {
        var gm = GameManager.I;
        if (!gm.HasItem("crowbar"))
        {
            AudioDirector.Play("locked", transform.position, 0.8f);
            gm.Toast("NAILED SHUT   -   YOU NEED A BAR");
            return;
        }
        StartCoroutine(Pry());
    }

    IEnumerator Pry()
    {
        interactEnabled = false;
        GameManager.I.QueueSave();
        var col = GetComponent<Collider>();
        if (col != null) col.enabled = false;
        AudioDirector.Play("creak", transform.position, 0.9f, 0.8f, 30f);
        for (int i = 0; i < planks.Length; i++)
        {
            if (planks[i] != null) StartCoroutine(Fall(planks[i].transform));
            AudioDirector.Play("knock", transform.position, 0.5f, 1.2f, 25f);
            yield return new WaitForSeconds(0.35f);
        }
        GameManager.I.Toast("THE BOARDS COME AWAY");
        yield return new WaitForSeconds(2.5f);
        Destroy(gameObject);
    }

    IEnumerator Fall(Transform t)
    {
        Vector3 p0 = t.position;
        Quaternion r0 = t.rotation;
        Quaternion r1 = r0 * Quaternion.Euler(Random.Range(-40f, 40f), Random.Range(-20f, 20f), Random.Range(-70f, 70f));
        for (float k = 0f; k < 1f; k += Time.deltaTime / 0.7f)
        {
            t.position = p0 + Vector3.down * (k * k * 1.1f) + Vector3.forward * (k * 0.2f);
            t.rotation = Quaternion.Slerp(r0, r1, k);
            yield return null;
        }
    }

    public string PersistCapture() { return interactEnabled ? "0" : "1"; }

    public void PersistRestore(string data)
    {
        if (data == "1") Destroy(gameObject);
    }
}

public class BeaconPost : Interactable, IPersist
{
    public BeaconPuzzle puzzle;
    public Light lampLight;
    public GameObject flame, halo;
    public bool lit;

    void Awake() { holdTime = 0.9f; prompt = "LIGHT BEACON"; }
    public override string GetPrompt() { return GameManager.I.player.HasLantern ? "LIGHT BEACON" : "NEED A FLAME"; }
    public override bool Available() { return !lit; }

    public override void Interact()
    {
        var gm = GameManager.I;
        if (!gm.player.HasLantern) { gm.Toast("YOU NEED A FLAME"); return; }
        lit = true;
        if (lampLight != null) lampLight.enabled = true;
        if (flame != null) flame.SetActive(true);
        if (halo != null) halo.SetActive(true);
        AudioDirector.Play("ignite", transform.position, 0.9f, 0.9f, 40f);
        if (puzzle != null) puzzle.OnLit();
        gm.QueueSave();
    }

    public string PersistCapture() { return lit ? "1" : "0"; }

    public void PersistRestore(string data)
    {
        if (data != "1") return;
        lit = true;
        if (lampLight != null) lampLight.enabled = true;
        if (flame != null) flame.SetActive(true);
        if (halo != null) halo.SetActive(true);
    }
}

public class BeaconPuzzle : MonoBehaviour, IPersist
{
    public int total = 5;
    public RisingPath path;
    int lit;

    public void OnLit()
    {
        lit++;
        GameManager.I.Toast("BEACON " + lit + " OF " + total);
        if (lit >= total) StartCoroutine(Solve());
    }

    IEnumerator Solve()
    {
        yield return new WaitForSeconds(1.4f);
        GameManager.I.Say("Out in the dark water, something begins to rise.", 5f);
        if (path != null) path.Rise();
    }

    public string PersistCapture() { return lit.ToString(); }

    public void PersistRestore(string data)
    {
        int n;
        if (int.TryParse(data, out n)) lit = Mathf.Clamp(n, 0, total);
    }
}

public class RisingPath : MonoBehaviour, IPersist
{
    public Transform[] boards;
    public float riseTo = 1.08f;
    bool started;

    public void Rise()
    {
        if (started) return;
        started = true;
        StartCoroutine(Run());
    }

    IEnumerator Run()
    {
        AudioDirector.Play("creak", boards[0].position, 0.8f, 0.7f, 70f);
        for (int i = 0; i < boards.Length; i++)
        {
            StartCoroutine(Lift(boards[i]));
            yield return new WaitForSeconds(0.16f);
        }
    }

    IEnumerator Lift(Transform b)
    {
        var col = b.GetComponent<Collider>();
        Vector3 from = b.position, to = new Vector3(from.x, riseTo, from.z);
        for (float t = 0f; t < 1f; t += Time.deltaTime / 1.6f)
        {
            b.position = Vector3.Lerp(from, to, Mathf.SmoothStep(0f, 1f, t));
            yield return null;
        }
        b.position = to;
        if (col != null) col.enabled = true;
    }

    public string PersistCapture() { return started ? "1" : "0"; }

    public void PersistRestore(string data)
    {
        if (data != "1" || boards == null) return;
        started = true;
        for (int i = 0; i < boards.Length; i++)
        {
            var b = boards[i];
            if (b == null) continue;
            b.position = new Vector3(b.position.x, riseTo, b.position.z);
            var col = b.GetComponent<Collider>();
            if (col != null) col.enabled = true;
        }
    }
}

public class StoneTurner : Interactable, IPersist
{
    public StoneCircle circle;
    public int steps;
    public float inwardYaw;
    public Renderer eye;
    float yaw;

    void Awake() { prompt = "TURN STONE"; }
    void Start() { yaw = inwardYaw + steps * 45f; transform.rotation = Quaternion.Euler(0f, yaw, 0f); }
    public override bool Available() { return circle == null || !circle.solved; }

    public override void Interact()
    {
        steps = (steps + 1) % 8;
        AudioDirector.Play("ladder", transform.position, 0.7f, 0.55f, 40f);
        if (circle != null) circle.Check();
        GameManager.I.QueueSave();
    }

    void Update()
    {
        float target = inwardYaw + steps * 45f;
        yaw = Mathf.MoveTowardsAngle(yaw, target, Time.deltaTime * 80f);
        transform.rotation = Quaternion.Euler(0f, yaw, 0f);
    }

    public void Awaken(Material m) { if (eye != null) eye.sharedMaterial = m; }

    public string PersistCapture() { return steps.ToString(); }

    public void PersistRestore(string data)
    {
        int n;
        if (!int.TryParse(data, out n)) return;
        steps = ((n % 8) + 8) % 8;
        yaw = inwardYaw + steps * 45f;
        transform.rotation = Quaternion.Euler(0f, yaw, 0f);
    }
}

public class StoneCircle : MonoBehaviour, IPersist
{
    public StoneTurner[] stones;
    public Transform lid;
    public GameObject reward;
    public Material eyeOn;
    public bool solved;

    public void Check()
    {
        if (solved) return;
        foreach (var s in stones) if (s.steps != 0) return;
        solved = true;
        StartCoroutine(Open());
    }

    IEnumerator Open()
    {
        yield return new WaitForSeconds(0.9f);
        foreach (var s in stones) s.Awaken(eyeOn);
        AudioDirector.Play("creak", lid.position, 0.9f, 0.6f, 50f);
        AudioDirector.Play("bell", lid.position, 0.5f, 0.6f, 90f);
        GameManager.I.Say("Something under the altar shifts.", 4f);
        Vector3 a = lid.position, b = a + Vector3.right * 1.7f;
        for (float t = 0f; t < 1f; t += Time.deltaTime / 2.2f)
        {
            lid.position = Vector3.Lerp(a, b, Mathf.SmoothStep(0f, 1f, t));
            yield return null;
        }
        lid.position = b;
        if (reward != null) reward.SetActive(true);
    }

    public string PersistCapture() { return solved ? "1" : "0"; }

    public void PersistRestore(string data)
    {
        if (data != "1") return;
        solved = true;
        if (stones != null)
            foreach (var s in stones) if (s != null) s.Awaken(eyeOn);
        if (lid != null) lid.position = lid.position + Vector3.right * 1.7f;
    }
}

public class SegDisplay : MonoBehaviour
{
    static readonly int[] masks = { 63, 6, 91, 79, 102, 109, 125, 7, 127, 111 };
    readonly GameObject[] segs = new GameObject[7];

    public static SegDisplay Create(Transform parent, Vector3 localPos, float h, Material mat)
    {
        var go = new GameObject("Seg");
        go.transform.SetParent(parent, false);
        go.transform.localPosition = localPos;
        var sd = go.AddComponent<SegDisplay>();
        float w = h * 0.55f, t = h * 0.11f, hw = w * 0.5f, hh = h * 0.5f;
        Vector3[] pos =
        {
            new Vector3(0f, hh - t * 0.5f, 0f), new Vector3(hw - t * 0.5f, hh * 0.5f, 0f), new Vector3(hw - t * 0.5f, -hh * 0.5f, 0f),
            new Vector3(0f, -hh + t * 0.5f, 0f), new Vector3(-hw + t * 0.5f, -hh * 0.5f, 0f), new Vector3(-hw + t * 0.5f, hh * 0.5f, 0f), Vector3.zero
        };
        Vector3[] size =
        {
            new Vector3(w - t, t, t), new Vector3(t, hh - t, t), new Vector3(t, hh - t, t), new Vector3(w - t, t, t),
            new Vector3(t, hh - t, t), new Vector3(t, hh - t, t), new Vector3(w - t, t, t)
        };
        for (int i = 0; i < 7; i++)
        {
            var s = GameObject.CreatePrimitive(PrimitiveType.Cube);
            Object.Destroy(s.GetComponent<Collider>());
            s.transform.SetParent(go.transform, false);
            s.transform.localPosition = pos[i];
            s.transform.localScale = size[i];
            var r = s.GetComponent<Renderer>();
            r.sharedMaterial = mat;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            sd.segs[i] = s;
        }
        sd.Show(0);
        return sd;
    }

    public void Show(int d)
    {
        int m = masks[((d % 10) + 10) % 10];
        for (int i = 0; i < 7; i++) segs[i].SetActive((m & (1 << i)) != 0);
    }
}

public class DialWheel : Interactable
{
    public DialLock owner;
    public int index;
    public SegDisplay display;

    void Awake() { prompt = "TURN DIAL"; }
    public override bool Available() { return owner != null && !owner.solved; }

    public override void Interact()
    {
        owner.value[index] = (owner.value[index] + 1) % 10;
        display.Show(owner.value[index]);
        AudioDirector.Play("click", transform.position, 0.8f, 1.2f, 14f);
        owner.Check();
        GameManager.I.QueueSave();
    }
}

public class DialLock : MonoBehaviour, IPersist
{
    public int[] code;
    public int[] value;
    public DialWheel[] wheels;
    public System.Action onOpen;
    public bool solved;

    public static DialLock Build(Transform parent, Vector3 center, float yaw, int[] code)
    {
        var go = new GameObject("DialLock");
        go.transform.SetParent(parent, false);
        go.transform.position = center;
        go.transform.rotation = Quaternion.Euler(0f, yaw, 0f);
        var dl = go.AddComponent<DialLock>();
        dl.code = code;
        dl.value = new int[code.Length];
        dl.wheels = new DialWheel[code.Length];
        var plateMat = Surfaces.Metal(new Color(0.10f, 0.10f, 0.11f), 0.45f);
        var digitMat = Surfaces.Glow(new Color(1.7f, 0.95f, 0.3f));
        float span = 0.3f;
        var plate = GameObject.CreatePrimitive(PrimitiveType.Cube);
        Object.Destroy(plate.GetComponent<Collider>());
        plate.transform.SetParent(go.transform, false);
        plate.transform.localScale = new Vector3(span * code.Length + 0.1f, 0.42f, 0.05f);
        plate.GetComponent<Renderer>().sharedMaterial = plateMat;
        plate.GetComponent<Renderer>().enabled = false;
        var trim = new Forge(code.Length * 7 + code[0]);
        float pw = span * code.Length + 0.1f;
        trim.Box(plateMat, Vector3.zero, new Vector3(pw, 0.42f, 0.05f), Quaternion.identity, 0.018f);
        var brass = Surfaces.Metal(new Color(0.55f, 0.42f, 0.16f), 0.55f);
        foreach (float sx in new[] { -1f, 1f })
            foreach (float sy in new[] { -1f, 1f })
                trim.Ball(brass, new Vector3(sx * (pw * 0.5f - 0.03f), sy * 0.18f, -0.028f), Vector3.one * 0.014f, 10);
        for (int i = 0; i < code.Length; i++)
        {
            float wx = (i - (code.Length - 1) * 0.5f) * span;
            foreach (float sx in new[] { -0.132f, 0.132f }) trim.Rod(brass, new Vector3(wx + sx, -0.17f, -0.03f), new Vector3(wx + sx, 0.17f, -0.03f), 0.01f, 0.01f);
            foreach (float sy in new[] { -0.17f, 0.17f }) trim.Rod(brass, new Vector3(wx - 0.132f, sy, -0.03f), new Vector3(wx + 0.132f, sy, -0.03f), 0.01f, 0.01f);
        }
        trim.Build(go.transform);
        for (int i = 0; i < code.Length; i++)
        {
            float x = (i - (code.Length - 1) * 0.5f) * span;
            var w = new GameObject("Wheel" + i);
            w.transform.SetParent(go.transform, false);
            w.transform.localPosition = new Vector3(x, 0f, -0.06f);
            var bc = w.AddComponent<BoxCollider>();
            bc.size = new Vector3(0.27f, 0.36f, 0.14f);
            var wheel = w.AddComponent<DialWheel>();
            wheel.owner = dl; wheel.index = i;
            wheel.display = SegDisplay.Create(w.transform, new Vector3(0f, 0f, -0.01f), 0.24f, digitMat);
            dl.wheels[i] = wheel;
        }
        return dl;
    }

    public void Check()
    {
        if (solved) return;
        for (int i = 0; i < code.Length; i++) if (value[i] != code[i]) return;
        solved = true;
        AudioDirector.Play("key", transform.position, 0.9f);
        GameManager.I.Toast("IT CLICKS OPEN");
        if (onOpen != null) onOpen();
    }

    public string PersistCapture()
    {
        var sb = new System.Text.StringBuilder();
        for (int i = 0; i < value.Length; i++) sb.Append(value[i]);
        sb.Append(solved ? 'S' : 'U');
        return sb.ToString();
    }

    public void PersistRestore(string data)
    {
        if (string.IsNullOrEmpty(data) || value == null) return;
        for (int i = 0; i < value.Length && i < data.Length - 1; i++)
        {
            value[i] = Mathf.Clamp(data[i] - '0', 0, 9);
            if (wheels != null && i < wheels.Length && wheels[i] != null && wheels[i].display != null) wheels[i].display.Show(value[i]);
        }
        if (data[data.Length - 1] == 'S' && !solved)
        {
            solved = true;
            if (onOpen != null) onOpen();
        }
    }
}

public class GlowReveal : MonoBehaviour
{
    public float radius = 10f;
    public string noteId;
    public Vector3 watchPoint;
    Renderer[] rs;
    bool shown = true;
    float looked;

    public void Collect() { rs = GetComponentsInChildren<Renderer>(false); }

    void Update()
    {
        var gm = GameManager.I;
        var pl = PlayerController.I;
        if (gm == null || pl == null) return;
        if (rs == null) Collect();
        bool vis = gm.Playing && !pl.LanternOn && Vector3.Distance(pl.transform.position, transform.position) < radius;
        if (vis != shown)
        {
            shown = vis;
            for (int i = 0; i < rs.Length; i++) if (rs[i] != null) rs[i].enabled = vis;
        }
        if (vis && !string.IsNullOrEmpty(noteId) && !gm.HasNote(noteId))
        {
            var cam = Camera.main;
            if (cam != null && LookCheck.Seen(cam, watchPoint, 9f)) looked += Time.deltaTime;
            else looked = Mathf.Max(0f, looked - Time.deltaTime);
            if (looked > 1.4f)
            {
                gm.AddNote(noteId);
                gm.Say("The paint only shows in the dark.", 4f);
            }
        }
    }
}

public class ShipLanterns : MonoBehaviour
{
    public GameObject[] glints;
    Coroutine co;

    public void Kindle() { if (co != null) StopCoroutine(co); co = StartCoroutine(Run(true)); }
    public void Douse() { if (co != null) StopCoroutine(co); co = StartCoroutine(Run(false)); }

    IEnumerator Run(bool on)
    {
        for (int i = 0; i < glints.Length; i++)
        {
            var g = glints[on ? i : glints.Length - 1 - i];
            if (g != null) g.SetActive(on);
            yield return new WaitForSeconds(on ? 0.11f : 0.04f);
        }
    }
}
