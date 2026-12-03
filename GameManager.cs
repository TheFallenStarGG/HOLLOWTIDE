using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

// Game state: title / playing / finale / complete, inventory, journal, checkpoints, fades, blackout recovery,
// and the colour grading that follows the player's unease.
public class GameManager : MonoBehaviour
{
    public enum State { Loading, Title, Playing, Finale, Complete }

    public static GameManager I;
    public State state = State.Loading;
    public PlayerController player;
    public Camera cam;

    // post processing (set by Bootstrap)
    public Bloom bloom; public Vignette vignette; public FilmGrain grain; public ChromaticAberration chroma;
    public ColorAdjustments color; public LensDistortion lens;
    public float baseFog = 0.021f;

    public bool Playing { get { return state == State.Playing; } }
    public bool GateOpen { get; private set; }
    public bool WatchersActive { get { return GateOpen && state == State.Playing; } }
    public bool InputBlocked { get { return menuOpen || transitioning; } }
    public bool CaptionShown { get; private set; }

    readonly HashSet<string> items = new HashSet<string>();
    readonly HashSet<string> notes = new HashSet<string>();
    bool menuOpen, transitioning, blackingOut, dirty;
    float playTime, uSmooth, fogMul = 1f, lastObjCheck;
    Vector3 checkpoint; float checkpointYaw;
    string lastObjective = "";
    AudioSource hum;
    int blackouts;

    public static readonly Vector3 TitlePos = new Vector3(0.7f, 0.9f, -11.8f);

    // ------------------------------------------------------------ inventory / journal
    public bool HasItem(string id) { return items.Contains(id); }
    public bool HasNote(string id) { return notes.Contains(id); }
    public int NotesFound { get { return notes.Count; } }

    public void GiveItem(string id)
    {
        items.Add(id);
        Toast("+ " + Story.ItemName(id));
        if (id == "lantern")
        {
            player.EquipLantern();
            Say("It still has oil. Not much.", 4f);
        }
    }

    public void ReadNote(NoteData n)
    {
        if (notes.Add(n.Id)) Toast("ADDED TO JOURNAL");
        MenuSystem.I.ShowReader(n, MenuSystem.Page.None);
    }

    public string ItemsText()
    {
        var l = new List<string>();
        foreach (var k in new[] { "lantern", "gatekey", "cottagekey", "towerkey", "oil", "mantle", "crank" })
            if (items.Contains(k)) l.Add(Story.ItemName(k));
        return l.Count == 0 ? "CARRYING:  nothing" : "CARRYING:  " + string.Join("   /   ", l.ToArray());
    }

    public string ObjectiveText()
    {
        if (!HasItem("lantern")) return "Find a light.";
        if (!GateOpen) return HasItem("gatekey") ? "Unlock the cliff gate." : "Something here will open the cliff gate. Search the radio hut.";
        var miss = new List<string>();
        if (!HasItem("oil")) miss.Add("oil");
        if (!HasItem("mantle")) miss.Add("a mantle");
        if (!HasItem("crank")) miss.Add("a crank");
        if (miss.Count > 0)
            return (HasItem("towerkey") ? "" : "The lighthouse is locked. ") + "The lamp still needs " + string.Join(", ", miss.ToArray()) + ".";
        return "Climb the lighthouse. Light the lamp.";
    }

    public void OnGateOpened()
    {
        GateOpen = true;
        Say("The chain slides away. Beyond the gate, the path is very quiet.", 5f);
    }

    public void OnRadioHeard()
    {
        if (!GateOpen && !HasItem("gatekey")) Say("The key must be somewhere in this hut.", 4f);
    }

    // ------------------------------------------------------------ HUD helpers
    public void Toast(string s) { if (TouchControls.I != null) TouchControls.I.ShowToast(s); }
    public void Say(string s, float dur) { if (TouchControls.I != null) TouchControls.I.ShowSubtitle(s, dur); }
    public void ShowCaption(string big, string small, float dur) { CaptionShown = true; TouchControls.I.ShowCaption(big, small, dur); }

    void RefreshHud()
    {
        bool on = (state == State.Playing || state == State.Finale) && !menuOpen;
        TouchControls.I.SetHudActive(on, state == State.Finale);
    }

    public void SetMenuOpen(bool open, MenuSystem.Page p)
    {
        menuOpen = open;
        bool freeze = open && (state == State.Playing || state == State.Finale);
        Time.timeScale = freeze ? 0f : 1f;
        AudioListener.pause = freeze;
        RefreshHud();
    }

    public void ApplyQuality() { if (player != null) player.RefreshQuality(); }

    // ------------------------------------------------------------ flow
    public void Init(PlayerController p, Camera c)
    {
        I = this; player = p; cam = c;
        hum = gameObject.AddComponent<AudioSource>();
        hum.loop = true; hum.volume = 0f; hum.spatialBlend = 0f; hum.playOnAwake = false;
    }

    public void EnterTitle()
    {
        state = State.Title;
        ResetProgress();
        player.SetPose(TitlePos, 8f, 3f);
        player.SetLanternVisible(false);
        player.Frozen = true;
        TouchControls.I.SetPrompt("", false, 0f);
        RefreshHud();
        MenuSystem.I.Show(MenuSystem.Page.Main);
    }

    void ResetProgress()
    {
        items.Clear(); notes.Clear();
        GateOpen = false; CaptionShown = false; blackingOut = false; transitioning = false; menuOpen = false;
        playTime = 0f; blackouts = 0; fogMul = 1f; lastObjective = "";
        player.HasLantern = false; player.LanternOn = false; player.Oil = 100f; player.Unease = 0f;
        player.MoveLocked = false; player.Frozen = false;
        checkpoint = World.Spawn; checkpointYaw = World.SpawnYaw;
        if (hum != null) { hum.Stop(); hum.volume = 0f; }
        Time.timeScale = 1f; AudioListener.pause = false;
        RenderSettings.fogDensity = baseFog;
    }

    public void SetCheckpoint(Vector3 pos, float yaw) { checkpoint = pos; checkpointYaw = yaw; }

    public void StartGame() { if (!transitioning) StartCoroutine(StartRoutine()); }

    IEnumerator StartRoutine()
    {
        transitioning = true;
        MenuSystem.I.Show(MenuSystem.Page.None);
        yield return FadeTo(1f, 0.9f);
        if (dirty) yield return RebuildWorld();
        dirty = true;
        ResetProgress();
        transitioning = true;
        state = State.Playing;
        player.Frozen = false;
        player.SetPose(World.Spawn, World.SpawnYaw, 4f);
        player.SetLanternVisible(false);
        RefreshHud();
        yield return new WaitForSeconds(0.8f);
        ShowCaption("GULL'S END", "The light has been dark for three nights.", 6f);
        yield return FadeTo(0f, 2.6f);
        transitioning = false;
        yield return new WaitForSeconds(2.5f);
        TouchControls.I.ShowObjective(ObjectiveText());
        lastObjective = ObjectiveText();
    }

    public void RestartLevel() { if (!transitioning) StartCoroutine(RestartRoutine()); }

    IEnumerator RestartRoutine()
    {
        transitioning = true;
        Time.timeScale = 1f; AudioListener.pause = false;
        MenuSystem.I.Show(MenuSystem.Page.None);
        yield return FadeTo(1f, 0.6f);
        yield return RebuildWorld();
        ResetProgress();
        transitioning = true;
        state = State.Playing;
        player.SetPose(World.Spawn, World.SpawnYaw, 4f);
        player.SetLanternVisible(false);
        RefreshHud();
        yield return FadeTo(0f, 1.8f);
        transitioning = false;
        TouchControls.I.ShowObjective(ObjectiveText());
    }

    public void ToTitle() { if (!transitioning) StartCoroutine(ToTitleRoutine()); }

    IEnumerator ToTitleRoutine()
    {
        transitioning = true;
        Time.timeScale = 1f; AudioListener.pause = false;
        MenuSystem.I.Show(MenuSystem.Page.None);
        yield return FadeTo(1f, 0.6f);
        if (dirty) { yield return RebuildWorld(); dirty = false; }
        EnterTitle();
        yield return FadeTo(0f, 1.6f);
        transitioning = false;
    }

    IEnumerator RebuildWorld()
    {
        MenuSystem.I.SetLoading(true, "");
        yield return null;
        yield return World.Build(null);
        MenuSystem.I.SetLoading(false, null);
    }

    public IEnumerator FadeTo(float target, float dur)
    {
        float start = TouchControls.I.Fade;
        for (float t = 0f; t < 1f; t += Time.unscaledDeltaTime / Mathf.Max(0.01f, dur))
        {
            TouchControls.I.SetFade(Mathf.Lerp(start, target, Mathf.SmoothStep(0f, 1f, t)));
            yield return null;
        }
        TouchControls.I.SetFade(target);
    }

    public IEnumerator FadeTeleport(Vector3 pos, float yaw, float dur)
    {
        bool was = transitioning;
        transitioning = true;
        yield return FadeTo(1f, dur);
        player.SetPose(pos, yaw, 0f);
        yield return new WaitForSeconds(0.15f);
        yield return FadeTo(0f, dur);
        transitioning = was;
    }

    // Unease reached 1: slow fade out, wake at the last lit lamp. No sound sting, no penalty beyond time.
    public void Blackout()
    {
        if (blackingOut || state != State.Playing) return;
        StartCoroutine(BlackoutRoutine());
    }

    IEnumerator BlackoutRoutine()
    {
        blackingOut = true; transitioning = true; blackouts++;
        player.MoveLocked = true;
        yield return FadeTo(1f, 2.4f);
        player.SetPose(checkpoint, checkpointYaw, 0f);
        player.Unease = 0.4f;
        player.MoveLocked = false;
        if (player.HasLantern && player.Oil < 12f) player.AddOil(12f - player.Oil);
        yield return new WaitForSeconds(1.2f);
        Say("You wake near the last light.", 4f);
        yield return FadeTo(0f, 2.2f);
        transitioning = false; blackingOut = false;
    }

    // ------------------------------------------------------------ finale
    public void BeginFinale()
    {
        state = State.Finale;
        player.MoveLocked = true;
        player.Unease = 0f;
        RefreshHud();
        TouchControls.I.SetPrompt("", false, 0f);
        if (AudioDirector.I != null) AudioDirector.I.Intensity = 0.55f;
    }

    public void PlayHum()
    {
        hum.clip = ProcAudio.Get("hum");
        hum.Play();
        StartCoroutine(Ramp(hum, 0.55f, 8f));
    }

    IEnumerator Ramp(AudioSource s, float to, float dur)
    {
        float from = s.volume;
        for (float t = 0f; t < 1f; t += Time.deltaTime / dur) { s.volume = Mathf.Lerp(from, to, t); yield return null; }
        s.volume = to;
    }

    public void StartFogThin(float mul) { StartCoroutine(FogThin(mul)); }

    IEnumerator FogThin(float dur)
    {
        float from = fogMul;
        for (float t = 0f; t < 1f; t += Time.deltaTime / (dur * 4f)) { fogMul = Mathf.Lerp(from, 0.5f, t); yield return null; }
        fogMul = 0.5f;
    }

    public void CompleteLevel()
    {
        state = State.Complete;
        RefreshHud();
        int m = Mathf.FloorToInt(playTime / 60f), s = Mathf.FloorToInt(playTime % 60f);
        string body = "TIME   " + m.ToString("00") + ":" + s.ToString("00")
                    + "\nNOTES FOUND   " + notes.Count + " / " + Story.Total
                    + "\nTIMES YOU LOST YOUR NERVE   " + blackouts
                    + "\n\nSomething is standing at the edge of the light.\nIt is not leaving.";
        MenuSystem.I.ShowResults("THE LIGHT IS LIT", body);
    }

    // ------------------------------------------------------------ per-frame
    void Update()
    {
        if (player == null || TouchControls.I == null) return;
        float dt = Time.deltaTime;
        if (state == State.Playing && !menuOpen) playTime += dt;

        float u = state == State.Playing ? player.Unease : 0f;
        uSmooth = Mathf.Lerp(uSmooth, u, Time.unscaledDeltaTime * 2f);
        TouchControls.I.SetUnease(uSmooth * 0.7f);
        TouchControls.I.SetOil(player.Oil / 100f, player.HasLantern && state != State.Title, player.LanternOn);
        if (AudioDirector.I != null) { AudioDirector.I.Unease = uSmooth; if (state == State.Title) AudioDirector.I.Intensity = 0.85f; else if (state == State.Playing) AudioDirector.I.Intensity = 1f; }

        World.TickZones(player.transform.position, state == State.Playing);

        // objective hint refresh
        if (state == State.Playing)
        {
            lastObjCheck += Time.unscaledDeltaTime;
            if (lastObjCheck > 1f)
            {
                lastObjCheck = 0f;
                string o = ObjectiveText();
                if (o != lastObjective && !transitioning) { lastObjective = o; TouchControls.I.ShowObjective(o); }
            }
        }

        // colour grading follows unease
        float b = GameSettings.Brightness;
        if (color != null)
        {
            color.postExposure.value = 0.35f + (b - 1f) * 1.6f;
            color.saturation.value = -8f - uSmooth * 42f;
            color.contrast.value = 12f + uSmooth * 14f;
        }
        if (vignette != null) vignette.intensity.value = 0.30f + uSmooth * 0.32f;
        if (bloom != null) bloom.intensity.value = 0.55f + (state == State.Finale ? 0.35f : 0f);
        if (grain != null) { grain.active = GameSettings.Grain; grain.intensity.value = 0.16f + uSmooth * 0.45f; }
        if (chroma != null) { chroma.active = GameSettings.Grain; chroma.intensity.value = uSmooth * 0.6f; }
        if (lens != null) lens.intensity.value = -uSmooth * 0.22f * (0.7f + 0.3f * Mathf.Sin(Time.time * 1.7f));
        RenderSettings.fogDensity = baseFog * fogMul * (1f + uSmooth * 0.3f);
        if (cam != null) cam.fieldOfView = 68f + Mathf.Sin(Time.time * 1.4f) * uSmooth * 2.2f;
    }
}
