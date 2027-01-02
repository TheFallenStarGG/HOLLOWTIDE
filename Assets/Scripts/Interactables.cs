using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public abstract class Interactable : MonoBehaviour
{
    public string prompt = "USE";
    public float holdTime = 0f;
    public bool interactEnabled = true;
    public virtual string GetPrompt() { return prompt; }
    public virtual bool Available() { return interactEnabled; }
    public abstract void Interact();
}

public class SurfaceTag : MonoBehaviour { public string kind = "wood"; }

public class ItemPickup : Interactable, IPersist
{
    public string itemId, itemName;
    public float oil;
    public System.Action<ItemPickup> onTaken;
    bool taken;

    public override void Interact()
    {
        var gm = GameManager.I;
        taken = true;
        if (oil > 0f) { gm.player.AddOil(oil); gm.Toast("+ LAMP OIL"); }
        else gm.GiveItem(itemId);
        AudioDirector.Play2D(itemId == "lantern" ? "click" : "pickup", 0.8f);
        if (onTaken != null) onTaken(this);
        gm.QueueSave();
        Destroy(gameObject);
    }

    public string PersistCapture()
    {
        if (taken) return SaveSystem.Gone;
        return gameObject.activeSelf ? "1" : "0";
    }

    public void PersistRestore(string data)
    {
        gameObject.SetActive(data == "1");
    }
}

public class NoteItem : Interactable
{
    public NoteData note;
    public override void Interact()
    {
        AudioDirector.Play2D("paper", 0.8f);
        GameManager.I.ReadNote(note);
    }
}

public class Door : Interactable, IPersist
{
    public Transform leafA, leafB;
    public float signA = 1f, signB = -1f, openAngle = 100f;
    public string keyId;
    public string lockedText = "LOCKED";
    public GameObject chain;
    public System.Action onOpened;
    public bool open { get; private set; }
    public bool unlocked { get; private set; }
    Quaternion baseA, baseB;
    bool inited;
    float cur, target, shake;

    void Init()
    {
        if (inited) return;
        inited = true;
        if (leafA != null) baseA = leafA.localRotation;
        if (leafB != null) baseB = leafB.localRotation;
    }

    bool Locked { get { return keyId != null && !unlocked; } }

    public override string GetPrompt()
    {
        if (Locked) return GameManager.I.HasItem(keyId) ? "UNLOCK" : "LOCKED";
        return open ? "CLOSE" : "OPEN";
    }

    public override void Interact()
    {
        Init();
        var gm = GameManager.I;
        if (Locked)
        {
            if (gm.HasItem(keyId))
            {
                unlocked = true;
                AudioDirector.Play("key", transform.position, 0.9f);
                gm.Toast("UNLOCKED");
                if (chain != null) chain.SetActive(false);
                SetOpen(true, false);
                gm.QueueSave();
            }
            else
            {
                AudioDirector.Play("locked", transform.position, 0.8f);
                gm.Toast(lockedText);
                shake = 0.35f;
            }
            return;
        }
        SetOpen(!open, false);
        gm.QueueSave();
    }

    public void SetOpen(bool o, bool silent)
    {
        Init();
        if (open == o) return;
        open = o;
        target = o ? openAngle : 0f;
        if (!silent) AudioDirector.Play(o ? "door_open" : "door_close", transform.position, 0.8f, Random.Range(0.92f, 1.05f), 35f);
        if (o && onOpened != null) { var cb = onOpened; onOpened = null; cb(); }
    }

    public string PersistCapture()
    {
        return (unlocked ? "1" : "0") + (open ? "1" : "0");
    }

    public void PersistRestore(string data)
    {
        if (string.IsNullOrEmpty(data) || data.Length < 2) return;
        Init();
        bool u = data[0] == '1';
        bool o = data[1] == '1';
        if (u)
        {
            unlocked = true;
            if (chain != null) chain.SetActive(false);
        }
        if (u || o) onOpened = null;
        open = o;
        target = o ? openAngle : 0f;
        cur = target;
    }

    void Update()
    {
        Init();
        cur = Mathf.MoveTowards(cur, target, Time.deltaTime * 85f);
        float s = 0f;
        if (shake > 0f) { shake -= Time.deltaTime; s = Mathf.Sin(Time.time * 70f) * shake * 3f; }
        if (leafA != null) leafA.localRotation = baseA * Quaternion.Euler(0f, signA * cur + s, 0f);
        if (leafB != null) leafB.localRotation = baseB * Quaternion.Euler(0f, signB * cur - s, 0f);
    }
}

public class LampStation : Interactable, IPersist
{
    public Light lampLight;
    public GameObject flame, halo;
    public bool lit;
    public Vector3 respawn;
    public float respawnYaw;
    bool refilled;

    void Awake() { holdTime = 1.1f; prompt = "LIGHT LAMP"; }

    public override string GetPrompt() { return GameManager.I.player.HasLantern ? "LIGHT LAMP" : "NEED A FLAME"; }
    public override bool Available() { return !lit; }

    public override void Interact()
    {
        var gm = GameManager.I;
        if (!gm.player.HasLantern) { gm.Toast("YOU NEED A FLAME"); return; }
        Ignite(false);
    }

    public void Ignite(bool silent)
    {
        lit = true;
        if (lampLight != null) lampLight.enabled = true;
        if (flame != null) flame.SetActive(true);
        if (halo != null) halo.SetActive(true);
        if (silent) return;
        AudioDirector.Play("ignite", transform.position, 0.9f);
        var gm = GameManager.I;
        gm.SetCheckpoint(respawn, respawnYaw);
        if (!refilled) { refilled = true; gm.player.AddOil(18f); }
        gm.Toast("LAMP LIT   -   CHECKPOINT");
    }

    public void Snuff()
    {
        if (!lit) return;
        lit = false;
        if (lampLight != null) lampLight.enabled = false;
        if (flame != null) flame.SetActive(false);
        if (halo != null) halo.SetActive(false);
        AudioDirector.Play("snuff", transform.position, 0.5f, 1f, 25f);
    }

    public string PersistCapture()
    {
        return (lit ? "1" : "0") + (refilled ? "1" : "0");
    }

    public void PersistRestore(string data)
    {
        if (string.IsNullOrEmpty(data) || data.Length < 2) return;
        refilled = data[1] == '1';
        if (data[0] == '1') Ignite(true);
    }
}

public class CandleStand : Interactable, IPersist
{
    public int index;
    public CandlePuzzle puzzle;
    public Light candleLight;
    public GameObject flame;
    public bool lit;
    void Awake() { holdTime = 0.6f; prompt = "LIGHT CANDLE"; }
    public override string GetPrompt() { return GameManager.I.player.HasLantern ? "LIGHT CANDLE" : "NEED A FLAME"; }
    public override bool Available() { return !lit && !puzzle.solved; }
    public override void Interact()
    {
        if (!GameManager.I.player.HasLantern) { GameManager.I.Toast("YOU NEED A FLAME"); return; }
        puzzle.Try(this);
    }
    public void SetLit(bool v)
    {
        lit = v;
        if (candleLight != null) candleLight.enabled = v;
        if (flame != null) flame.SetActive(v);
    }

    public string PersistCapture() { return lit ? "1" : "0"; }
    public void PersistRestore(string data) { SetLit(data == "1"); }
}

public class CandlePuzzle : MonoBehaviour, IPersist
{
    public CandleStand[] stands;
    public int[] order;
    public Transform lid;
    public GameObject keyItem;
    public bool solved;
    int step;

    public void Try(CandleStand s)
    {
        if (s.index == order[step])
        {
            s.SetLit(true);
            AudioDirector.Play("ignite", s.transform.position, 0.5f, 1.3f, 20f);
            step++;
            if (step >= order.Length) Solve();
        }
        else
        {
            foreach (var c in stands) c.SetLit(false);
            step = 0;
            AudioDirector.Play("snuff", s.transform.position, 0.8f, 0.9f, 25f);
            GameManager.I.Toast("THE FLAMES REFUSE");
        }
        GameManager.I.QueueSave();
    }

    void Solve()
    {
        solved = true;
        StartCoroutine(OpenLid());
    }

    IEnumerator OpenLid()
    {
        yield return new WaitForSeconds(0.8f);
        AudioDirector.Play("creak", lid.position, 0.6f, 1.1f, 25f);
        GameManager.I.Say("Something shifts inside the offering box.", 4f);
        if (keyItem != null) keyItem.SetActive(true);
        Quaternion a = lid.localRotation, b = a * Quaternion.Euler(105f, 0f, 0f);
        for (float t = 0f; t < 1f; t += Time.deltaTime / 1.4f)
        {
            lid.localRotation = Quaternion.Slerp(a, b, Mathf.SmoothStep(0f, 1f, t));
            yield return null;
        }
        lid.localRotation = b;
    }

    public string PersistCapture()
    {
        return (solved ? "1" : "0") + step;
    }

    public void PersistRestore(string data)
    {
        if (string.IsNullOrEmpty(data)) return;
        solved = data[0] == '1';
        int s;
        if (!int.TryParse(data.Substring(1), out s)) s = 0;
        step = Mathf.Clamp(s, 0, order != null ? order.Length : 0);
        if (solved && lid != null) lid.localRotation = lid.localRotation * Quaternion.Euler(105f, 0f, 0f);
    }
}

public class ClimbLink : Interactable
{
    public Vector3 top, bottom;
    public float topYaw, bottomYaw, splitY;
    void Awake() { prompt = "CLIMB"; }
    bool Above { get { return PlayerController.I != null && PlayerController.I.transform.position.y > splitY; } }
    public override string GetPrompt() { return Above ? "CLIMB DOWN" : "CLIMB UP"; }
    public override void Interact()
    {
        bool above = Above;
        AudioDirector.Play("ladder", transform.position, 0.8f);
        GameManager.I.StartCoroutine(GameManager.I.FadeTeleport(above ? bottom : top, above ? bottomYaw : topYaw, 0.35f));
    }
}

public class RadioSet : Interactable, IPersist
{
    public Light dial;
    AudioSource loop;
    bool playing, heard;
    void Awake() { prompt = "TUNE RADIO"; }
    public override string GetPrompt() { return heard ? "RADIO" : "TUNE RADIO"; }
    public override bool Available() { return !playing; }
    public override void Interact() { StartCoroutine(Transmission()); }

    void EnsureLoop()
    {
        if (loop != null) return;
        loop = gameObject.AddComponent<AudioSource>();
        loop.clip = ProcAudio.Get("static");
        loop.loop = true; loop.spatialBlend = 1f; loop.minDistance = 1.5f; loop.maxDistance = 26f;
        loop.rolloffMode = AudioRolloffMode.Linear; loop.volume = 0f;
        loop.Play();
    }

    IEnumerator Transmission()
    {
        playing = true;
        EnsureLoop();
        if (dial != null) dial.enabled = true;
        loop.volume = 0.35f;
        yield return new WaitForSeconds(1.2f);
        for (int i = 0; i < Story.RadioLines.Length; i++)
        {
            AudioDirector.Play("voice" + i, transform.position, 0.9f, 1f, 20f);
            GameManager.I.Say(Story.RadioLines[i], 5.2f);
            yield return new WaitForSeconds(5.8f);
        }
        loop.volume = 0.12f;
        heard = true;
        playing = false;
        GameManager.I.OnRadioHeard();
        GameManager.I.QueueSave();
    }

    public void ChatterFromAfar()
    {
        EnsureLoop();
        loop.volume = 0.2f;
    }

    public string PersistCapture() { return heard ? "1" : "0"; }

    public void PersistRestore(string data)
    {
        if (data != "1") return;
        heard = true;
        EnsureLoop();
        loop.volume = 0.12f;
        if (dial != null) dial.enabled = true;
    }
}

public class LampAssembly : Interactable, IPersist
{
    public GameObject[] visuals;
    public GameObject flameVisual;
    public Light lampLight;
    public Transform beamRoot;
    public Light beamLight;
    public Drowned[] figures;
    public Vector3 towerPos;
    public Transform galleryDoor;
    public bool turning;
    public float rot, turnSpeed = 22f;
    readonly bool[] placed = new bool[5];
    bool finale;

    void Awake() { prompt = "LAMP"; }

    int NextPart()
    {
        var gm = GameManager.I;
        for (int i = 0; i < GameManager.Parts.Length; i++)
            if (!placed[i] && gm.HasItem(GameManager.Parts[i])) return i;
        return -1;
    }

    bool Complete
    {
        get
        {
            for (int i = 0; i < placed.Length; i++) if (!placed[i]) return false;
            return true;
        }
    }

    public override string GetPrompt()
    {
        int n = NextPart();
        if (n >= 0)
        {
            switch (GameManager.Parts[n])
            {
                case "oil": return "POUR LAMP OIL";
                case "mantle": return "SEAT THE MANTLE";
                case "crank": return "FIT THE CRANK";
                case "lens": return "SET THE LENS";
                default: return "HANG THE WEIGHT";
            }
        }
        if (Complete) return "LIGHT THE LAMP";
        return "THE LAMP IS INCOMPLETE";
    }

    public override bool Available() { return !finale; }

    public override void Interact()
    {
        var gm = GameManager.I;
        int n = NextPart();
        if (n >= 0)
        {
            placed[n] = true;
            if (visuals != null && n < visuals.Length && visuals[n] != null) visuals[n].SetActive(true);
            AudioDirector.Play("ladder", transform.position, 0.6f, 1.4f);
            gm.Toast(Story.ItemName(GameManager.Parts[n]) + " FITTED");
            if (Complete) { holdTime = 2.4f; gm.Say("It is ready. All that is left is to light it.", 4f); }
            gm.QueueSave();
            return;
        }
        if (!Complete)
        {
            var miss = new List<string>();
            for (int i = 0; i < placed.Length; i++) if (!placed[i]) miss.Add(Story.ItemName(GameManager.Parts[i]));
            gm.Toast("STILL MISSING:  " + string.Join(", ", miss.ToArray()));
            return;
        }
        finale = true;
        gm.StartCoroutine(FinaleDirector.Run(this));
    }

    public string PersistCapture()
    {
        var sb = new System.Text.StringBuilder();
        for (int i = 0; i < placed.Length; i++) sb.Append(placed[i] ? '1' : '0');
        return sb.ToString();
    }

    public void PersistRestore(string data)
    {
        if (string.IsNullOrEmpty(data)) return;
        for (int i = 0; i < placed.Length && i < data.Length; i++)
        {
            placed[i] = data[i] == '1';
            if (visuals != null && i < visuals.Length && visuals[i] != null) visuals[i].SetActive(placed[i]);
        }
        if (Complete) holdTime = 2.4f;
    }

    void Update()
    {
        if (turning && beamRoot != null)
        {
            rot += Time.deltaTime * turnSpeed;
            beamRoot.rotation = Quaternion.Euler(0f, rot, 0f);
        }
    }
}

public class InteractProxy : Interactable
{
    public Interactable target;
    public override string GetPrompt() { return target.GetPrompt(); }
    public override bool Available() { return target.Available(); }
    public override void Interact() { target.Interact(); }
}
