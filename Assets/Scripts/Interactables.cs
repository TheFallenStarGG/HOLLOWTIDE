using System.Collections;
using System.Collections.Generic;
using UnityEngine;

// Everything the player can aim at and use. PlayerController raycasts from the screen centre and calls Interact().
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

public class ItemPickup : Interactable
{
    public string itemId, itemName;
    public float oil;                       // > 0: a flask that refills the lantern
    public System.Action<ItemPickup> onTaken;
    public override void Interact()
    {
        var gm = GameManager.I;
        if (oil > 0f) { gm.player.AddOil(oil); gm.Toast("+ LAMP OIL"); }
        else gm.GiveItem(itemId);
        AudioDirector.Play2D(itemId == "lantern" ? "click" : "pickup", 0.8f);
        if (onTaken != null) onTaken(this);
        Destroy(gameObject);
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

public class Door : Interactable
{
    public Transform leafA, leafB;
    public float signA = 1f, signB = -1f, openAngle = 100f;
    public string keyId;                    // null = never locked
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

public class LampStation : Interactable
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
}

public class CandleStand : Interactable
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
}

public class CandlePuzzle : MonoBehaviour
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
}

public class ClimbLink : Interactable
{
    public Vector3 dest;
    public float destYaw;
    void Awake() { prompt = "CLIMB"; }
    public override void Interact()
    {
        AudioDirector.Play("ladder", transform.position, 0.8f);
        GameManager.I.StartCoroutine(GameManager.I.FadeTeleport(dest, destYaw, 0.35f));
    }
}

public class RadioSet : Interactable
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
    }

    // later in the game the radio is heard turning itself on, far behind the player
    public void ChatterFromAfar()
    {
        EnsureLoop();
        loop.volume = 0.2f;
    }
}

// the lamp at the top of the lighthouse: install the three parts, then light it
public class LampAssembly : Interactable
{
    public GameObject oilVisual, mantleVisual, crankVisual, flameVisual;
    public Light lampLight;
    public Transform beamRoot;
    public Light beamLight;
    public Material beamMat;
    public Drowned[] figures;
    public Vector3 towerPos;
    bool oilIn, mantleIn, crankIn, finale;
    float rot;
    bool turning;

    void Awake() { prompt = "LAMP"; }

    string NextPart()
    {
        var gm = GameManager.I;
        if (!oilIn && gm.HasItem("oil")) return "oil";
        if (!mantleIn && gm.HasItem("mantle")) return "mantle";
        if (!crankIn && gm.HasItem("crank")) return "crank";
        return null;
    }
    bool Complete { get { return oilIn && mantleIn && crankIn; } }

    public override string GetPrompt()
    {
        string n = NextPart();
        if (n == "oil") return "POUR LAMP OIL";
        if (n == "mantle") return "SEAT THE MANTLE";
        if (n == "crank") return "FIT THE CRANK";
        if (Complete) return "LIGHT THE LAMP";
        return "THE LAMP IS INCOMPLETE";
    }
    public override bool Available() { return !finale; }

    public override void Interact()
    {
        var gm = GameManager.I;
        string n = NextPart();
        if (n != null)
        {
            if (n == "oil") { oilIn = true; if (oilVisual != null) oilVisual.SetActive(true); }
            if (n == "mantle") { mantleIn = true; if (mantleVisual != null) mantleVisual.SetActive(true); }
            if (n == "crank") { crankIn = true; if (crankVisual != null) crankVisual.SetActive(true); }
            AudioDirector.Play("ladder", transform.position, 0.6f, 1.4f);
            gm.Toast(Story.ItemName(n) + " FITTED");
            if (Complete) { holdTime = 2.4f; gm.Say("It is ready. All that is left is to light it.", 4f); }
            return;
        }
        if (!Complete)
        {
            var miss = new List<string>();
            if (!oilIn) miss.Add("OIL");
            if (!mantleIn) miss.Add("MANTLE");
            if (!crankIn) miss.Add("CRANK");
            gm.Toast("STILL MISSING:  " + string.Join(", ", miss.ToArray()));
            return;
        }
        finale = true;
        gm.StartCoroutine(Finale());
    }

    IEnumerator Finale()
    {
        var gm = GameManager.I;
        gm.BeginFinale();
        AudioDirector.Play2D("ignite", 1f);
        if (flameVisual != null) flameVisual.SetActive(true);
        if (lampLight != null) { lampLight.enabled = true; lampLight.intensity = 0f; }
        // lamp catches
        for (float t = 0f; t < 1f; t += Time.deltaTime / 3f)
        {
            if (lampLight != null) lampLight.intensity = Mathf.Lerp(0f, 5f, t);
            yield return null;
        }
        gm.PlayHum();
        yield return new WaitForSeconds(1.5f);
        // the beam begins to turn
        beamRoot.gameObject.SetActive(true);
        foreach (var bl in beamRoot.GetComponentsInChildren<Light>(true)) bl.enabled = true;
        turning = true;
        gm.StartFogThin(3.5f);
        float time = 0f;
        var revealed = new bool[figures.Length];
        while (time < 30f)
        {
            time += Time.deltaTime;
            float yaw = beamRoot.eulerAngles.y;
            for (int i = 0; i < figures.Length; i++)
            {
                if (revealed[i]) continue;
                Vector3 d = figures[i].restPos - beamRoot.position; d.y = 0f;
                float bearing = Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg;
                if (Mathf.Abs(Mathf.DeltaAngle(yaw, bearing)) < 14f || Mathf.Abs(Mathf.DeltaAngle(yaw + 180f, bearing)) < 14f)
                {
                    revealed[i] = true;
                    figures[i].Reveal(Random.value * 1.5f);
                }
            }
            if (time > 9f && !gm.CaptionShown) gm.ShowCaption("THE LIGHT IS LIT", "Something answers.", 6f);
            yield return null;
        }
        gm.CompleteLevel();
    }

    void Update()
    {
        if (turning && beamRoot != null)
        {
            rot += Time.deltaTime * 22f;
            beamRoot.rotation = Quaternion.Euler(0f, rot, 0f);
        }
    }
}

// forwards to another interactable (the second leaf of the gate)
public class InteractProxy : Interactable
{
    public Interactable target;
    public override string GetPrompt() { return target.GetPrompt(); }
    public override bool Available() { return target.Available(); }
    public override void Interact() { target.Interact(); }
}
