using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

public partial class GameManager : MonoBehaviour
{
    public enum State { Loading, Title, Playing, Finale, Complete, Intro }

    public const string ReleaseUrl = "https://github.com/TheFallenStarGG/HOLLOWTIDE/releases/latest";

    public static GameManager I;
    public State state = State.Loading;
    public PlayerController player;
    public Camera cam;

    public Bloom bloom; public Vignette vignette; public FilmGrain grain; public ChromaticAberration chroma;
    public ColorAdjustments color; public LensDistortion lens;
    public float baseFog = 0.024f;
    public float FovBias, ExposureBias, BloomBias;
    public float FogScale = 1f;
    public float CineUnease;

    public static readonly string[] Parts = { "oil", "mantle", "crank", "lens", "weight" };
    static readonly string[] ItemOrder = { "lantern", "gatekey", "cottagekey", "towerkey", "schoolkey", "hollowkey", "crowbar", "oil", "mantle", "crank", "lens", "weight" };

    public bool Playing { get { return state == State.Playing; } }
    public bool GateOpen { get; private set; }
    public bool WatchersActive { get { return GateOpen && state == State.Playing; } }
    public bool InputBlocked { get { return menuOpen || transitioning; } }
    public bool CaptionShown { get; private set; }
    public bool Restoring { get; private set; }

    readonly HashSet<string> items = new HashSet<string>();
    readonly HashSet<string> notes = new HashSet<string>();
    bool menuOpen, transitioning, blackingOut, dirty;
    bool runCommitted, saveQueued;
    float playTime, uSmooth, fogMul = 1f, lastObjCheck, snuffTimer, autoTimer;
    Vector3 checkpoint; float checkpointYaw;
    string lastObjective = "";
    AudioSource hum;
    int blackouts;

    public static readonly Vector3 TitlePos = new Vector3(0.7f, 0.9f, -11.8f);

    public bool HasItem(string id) { return items.Contains(id); }
    public bool HasNote(string id) { return notes.Contains(id); }
    public int NotesFound { get { return notes.Count; } }

    public int PartsHeld
    {
        get
        {
            int n = 0;
            foreach (var p in Parts) if (items.Contains(p)) n++;
            return n;
        }
    }

    public int Tier { get { return (GateOpen ? 1 : 0) + PartsHeld; } }

    public bool CanSave
    {
        get
        {
            if (state != State.Playing || transitioning || blackingOut || player == null) return false;
            if (runCommitted) return true;
            if (items.Count > 0 || notes.Count > 0)
            {
                runCommitted = true;
                return true;
            }
            return !SaveSystem.Exists();
        }
    }

    public void QueueSave() { saveQueued = true; }

    public SaveData CaptureState()
    {
        var d = new SaveData();
        Vector3 pos = player.transform.position;
        d.px = pos.x; d.py = pos.y; d.pz = pos.z;
        d.yaw = player.Yaw;
        float pitch = cam != null ? cam.transform.localEulerAngles.x : 0f;
        if (pitch > 180f) pitch -= 360f;
        d.pitch = Mathf.Clamp(pitch, -80f, 80f);
        d.hasLantern = player.HasLantern;
        d.lanternOn = player.LanternOn;
        d.oil = player.Oil;
        d.items = new List<string>(items);
        d.notes = new List<string>(notes);
        d.gateOpen = GateOpen;
        d.playTime = playTime;
        d.blackouts = blackouts;
        d.oilUsed = player.OilBurned;
        d.distance = player.Distance;
        d.cx = checkpoint.x; d.cy = checkpoint.y; d.cz = checkpoint.z;
        d.cyaw = checkpointYaw;
        return d;
    }

    void ApplyState(SaveData d)
    {
        items.Clear(); notes.Clear();
        for (int i = 0; i < d.items.Count; i++) items.Add(d.items[i]);
        for (int i = 0; i < d.notes.Count; i++) if (Story.Notes.ContainsKey(d.notes[i])) notes.Add(d.notes[i]);
        GateOpen = d.gateOpen;
        playTime = d.playTime;
        blackouts = d.blackouts;
        player.OilBurned = d.oilUsed;
        player.Distance = d.distance;
        checkpoint = new Vector3(d.cx, d.cy, d.cz);
        checkpointYaw = d.cyaw;
        if (checkpoint == Vector3.zero) { checkpoint = World.Spawn; checkpointYaw = World.SpawnYaw; }
        player.HasLantern = d.hasLantern;
        player.LanternOn = d.hasLantern && d.lanternOn && d.oil > 0.5f;
        player.Oil = Mathf.Clamp(d.oil, 0f, 100f);
        player.Unease = 0f;
        player.SetLanternVisible(d.hasLantern);
        Vector3 pos = new Vector3(d.px, d.py, d.pz);
        float yaw = d.yaw, pitch = d.pitch;
        if (pos.y < -1f || float.IsNaN(pos.x) || float.IsNaN(pos.z))
        {
            pos = checkpoint; yaw = checkpointYaw; pitch = 0f;
        }
        player.SetPose(pos, yaw, pitch);
    }

    public void GiveItem(string id)
    {
        items.Add(id);
        Toast("+ " + Story.ItemName(id));
        QueueSave();
        if (id == "lantern")
        {
            player.EquipLantern();
            Say("It still has oil. Not much.", 4f);
        }
    }

    public void ReadNote(NoteData n)
    {
        if (notes.Add(n.Id))
        {
            Toast("ADDED TO JOURNAL");
            QueueSave();
        }
        MenuSystem.I.ShowReader(n, MenuSystem.Page.None);
    }

    public void AddNote(string id)
    {
        if (notes.Add(id))
        {
            Toast("ADDED TO JOURNAL");
            QueueSave();
        }
    }

    public string ItemsText()
    {
        var l = new List<string>();
        foreach (var k in ItemOrder)
            if (items.Contains(k)) l.Add(Story.ItemName(k));
        return l.Count == 0 ? "CARRYING:  nothing" : "CARRYING:  " + string.Join("   /   ", l.ToArray());
    }

    string PartLabel(string p)
    {
        switch (p)
        {
            case "oil": return "oil";
            case "mantle": return "a mantle";
            case "crank": return "a crank";
            case "lens": return "the lens";
            default: return "the weight";
        }
    }

    string PartHint(string p)
    {
        switch (p)
        {
            case "oil": return HasItem("crowbar") ? "Oil is kept in the boathouse." : "The boathouse door is nailed shut. Look to the marsh.";
            case "mantle": return HasItem("cottagekey") ? "The mantle waits in the cottage attic." : "The cottage is locked. The chapel keeps its key.";
            case "crank": return "Try the bell tower.";
            case "lens":
                if (HasItem("hollowkey")) return "The lens is inside the Hollow quarry.";
                if (HasItem("schoolkey")) return "The school keeps a key to the Hollow.";
                return "The Hollow quarry keeps the lens. The tide stones guard the way.";
            default: return "The cannery safe holds it. Remember the tide table.";
        }
    }

    public string ObjectiveText()
    {
        if (!HasItem("lantern")) return "Find a light.";
        if (!GateOpen) return HasItem("gatekey") ? "Unlock the cliff gate." : "Something here will open the cliff gate. Search the radio hut.";
        var miss = new List<string>();
        string hint = null;
        foreach (var p in Parts)
        {
            if (HasItem(p)) continue;
            miss.Add(PartLabel(p));
            if (hint == null) hint = PartHint(p);
        }
        if (miss.Count > 0) return "The lamp needs " + string.Join(", ", miss.ToArray()) + ".   " + hint;
        if (!HasItem("towerkey")) return "Every part is found. The lighthouse door is locked. Try the keeper's cottage.";
        return "Climb the lighthouse. Light the lamp.";
    }

    public void OnGateOpened()
    {
        GateOpen = true;
        QueueSave();
        Say("The chain slides away. Beyond the gate, the island is very quiet.", 5f);
    }

    public void OnRadioHeard()
    {
        if (!GateOpen && !HasItem("gatekey")) Say("The key must be somewhere in this hut.", 4f);
    }

    public void Toast(string s) { if (!Restoring && TouchControls.I != null) TouchControls.I.ShowToast(s); }
    public void Say(string s, float dur) { if (!Restoring && TouchControls.I != null) TouchControls.I.ShowSubtitle(s, dur); }
    public void ShowCaption(string big, string small, float dur) { CaptionShown = true; TouchControls.I.ShowCaption(big, small, dur); }

    void RefreshHud()
    {
        bool on = state == State.Playing && !menuOpen;
        TouchControls.I.SetHudActive(on);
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

    public void Init(PlayerController p, Camera c)
    {
        I = this; player = p; cam = c;
        hum = gameObject.AddComponent<AudioSource>();
        hum.loop = true; hum.volume = 0f; hum.spatialBlend = 0f; hum.playOnAwake = false;
        GameSettings.ApplyWindow();
    }

    void OnApplicationFocus(bool focus)
    {
        if (focus) return;
#if HOLLOWTIDE_TRAILER
        return;
#endif
        SaveSystem.Save();
        if (!PlatformInfo.IsPc) return;
        if (state == State.Playing && !menuOpen && !transitioning && MenuSystem.I != null)
            MenuSystem.I.Show(MenuSystem.Page.Pause);
    }

    void OnApplicationPause(bool paused)
    {
        if (paused) SaveSystem.Save();
    }

    void OnApplicationQuit()
    {
        SaveSystem.Save();
    }

    void UpdateCursor()
    {
        bool free = menuOpen || state == State.Loading || state == State.Title || state == State.Complete;
        Cursor.lockState = free ? CursorLockMode.None : CursorLockMode.Locked;
        Cursor.visible = free;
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
        keepSave = false;
        GateOpen = false; CaptionShown = false; blackingOut = false; transitioning = false; menuOpen = false;
        playTime = 0f; blackouts = 0; fogMul = 1f; lastObjective = ""; snuffTimer = 0f;
        autoTimer = 0f; saveQueued = false; runCommitted = false; Restoring = false;
        FovBias = 0f; ExposureBias = 0f; BloomBias = 0f; FogScale = 1f; CineUnease = 0f;
        player.HasLantern = false; player.LanternOn = false; player.Oil = 100f; player.Unease = 0f;
        player.MoveLocked = false; player.Frozen = false;
        player.Cinema = false; player.CineShake = 0f;
        player.OilBurned = 0f; player.Distance = 0f;
        checkpoint = World.Spawn; checkpointYaw = World.SpawnYaw;
        if (hum != null) { hum.Stop(); hum.volume = 0f; }
        Time.timeScale = 1f; AudioListener.pause = false;
        RenderSettings.fogDensity = baseFog;
    }

    public void SetCheckpoint(Vector3 pos, float yaw) { checkpoint = pos; checkpointYaw = yaw; QueueSave(); }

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
        SaveSystem.Index();
        yield return IntroDirector.Play(this);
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

    public void ContinueGame()
    {
        if (transitioning || state != State.Title) return;
        var data = SaveSystem.Load();
        if (data == null)
        {
            SaveSystem.Delete();
            MenuSystem.I.Show(MenuSystem.Page.Main);
            return;
        }
        StartCoroutine(ContinueRoutine(data));
    }

    IEnumerator ContinueRoutine(SaveData data)
    {
        transitioning = true;
        MenuSystem.I.Show(MenuSystem.Page.None);
        yield return FadeTo(1f, 0.9f);
        if (dirty) yield return RebuildWorld();
        dirty = true;
        ResetProgress();
        transitioning = true;
        SaveSystem.Index();
        Restoring = true;
        state = State.Playing;
        player.Frozen = false;
        ApplyState(data);
        SaveSystem.RestoreWorld(data);
        yield return null;
        SaveSystem.SilenceSfx();
        Restoring = false;
        runCommitted = true;
        RefreshHud();
        lastObjective = ObjectiveText();
        yield return new WaitForSeconds(0.8f);
        ShowCaption("GULL'S END", "You come back to the dark.", 6f);
        yield return FadeTo(0f, 2.6f);
        transitioning = false;
        yield return new WaitForSeconds(2.5f);
        TouchControls.I.ShowObjective(ObjectiveText());
    }

    public void RestartLevel()
    {
        if (transitioning) return;
        FinaleDirector.Abort();
        StartCoroutine(RestartRoutine());
    }

    IEnumerator RestartRoutine()
    {
        transitioning = true;
        Time.timeScale = 1f; AudioListener.pause = false;
        MenuSystem.I.Show(MenuSystem.Page.None);
        yield return FadeTo(1f, 0.6f);
        yield return RebuildWorld();
        ResetProgress();
        transitioning = true;
        SaveSystem.Index();
        state = State.Playing;
        player.SetPose(World.Spawn, World.SpawnYaw, 4f);
        player.SetLanternVisible(false);
        RefreshHud();
        yield return FadeTo(0f, 1.8f);
        transitioning = false;
        TouchControls.I.ShowObjective(ObjectiveText());
    }

    public void ToTitle()
    {
        if (transitioning) return;
        SaveSystem.Save();
        FinaleDirector.Abort();
        StartCoroutine(ToTitleRoutine());
    }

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
        if (player.HasLantern && player.Oil < 14f) player.AddOil(14f - player.Oil);
        yield return new WaitForSeconds(1.2f);
        Say("You wake near the last light.", 4f);
        yield return FadeTo(0f, 2.2f);
        transitioning = false; blackingOut = false;
    }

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

    static string DistanceText(float meters)
    {
        if (meters >= 1000f) return (meters / 1000f).ToString("0.0") + " km";
        return Mathf.RoundToInt(meters) + " m";
    }

    bool keepSave;

    public void CompleteLevel()
    {
        if (!keepSave) SaveSystem.Delete();
        state = State.Complete;
        RefreshHud();
        int m = Mathf.FloorToInt(playTime / 60f), s = Mathf.FloorToInt(playTime % 60f);
        string time = m.ToString("00") + ":" + s.ToString("00");
        string walked = DistanceText(player.Distance);
        string oil = (player.OilBurned / 100f).ToString("0.0") + " full lanterns";
        string stats = "TIME   " + time
                     + "\nNOTES FOUND   " + notes.Count + " / " + Story.Total
                     + "\nDISTANCE WALKED   " + walked
                     + "\nOIL USED   " + oil.ToUpper()
                     + "\nTIMES YOU LOST YOUR NERVE   " + blackouts;
        string share = "I lit the lamp at Gull's End in the demo of Hollowtide!"
                     + "\n\nTime: " + time
                     + "\nNotes found: " + notes.Count + " / " + Story.Total
                     + "\nDistance walked: " + walked
                     + "\nOil used: " + oil
                     + "\nTimes I lost my nerve: " + blackouts
                     + "\n\n" + ReleaseUrl;
        MenuSystem.I.ShowResults("YOUR NIGHT AT GULL'S END", stats, share);
    }

    void Update()
    {
        if (player == null || TouchControls.I == null) return;
        if (PlatformInfo.IsPc) UpdateCursor();
        float dt = Time.deltaTime;
        if (state == State.Playing && !menuOpen) playTime += dt;

        float u = state == State.Playing ? player.Unease : (state == State.Intro ? CineUnease : 0f);
        uSmooth = Mathf.Lerp(uSmooth, u, Time.unscaledDeltaTime * 2f);
        TouchControls.I.SetUnease(uSmooth * 0.7f);
        TouchControls.I.SetOil(player.Oil / 100f, player.HasLantern && state != State.Title, player.LanternOn);
        if (AudioDirector.I != null) { AudioDirector.I.Unease = uSmooth; if (state == State.Title) AudioDirector.I.Intensity = 0.85f; else if (state == State.Playing) AudioDirector.I.Intensity = 1f; }

        World.TickZones(player.transform.position, state == State.Playing);

        if (state == State.Playing)
        {
            autoTimer += Time.unscaledDeltaTime;
            if (autoTimer > (saveQueued ? 2f : 20f) && CanSave)
            {
                autoTimer = 0f;
                saveQueued = false;
                SaveSystem.Save();
            }

            lastObjCheck += Time.unscaledDeltaTime;
            if (lastObjCheck > 1f)
            {
                lastObjCheck = 0f;
                string o = ObjectiveText();
                if (o != lastObjective && !transitioning) { lastObjective = o; TouchControls.I.ShowObjective(o); }
            }
            if (Tier >= 2 && !menuOpen)
            {
                snuffTimer += dt;
                if (snuffTimer > 7f)
                {
                    snuffTimer = 0f;
                    World.SnuffUnseenLamps(player.transform.position, 32f, 0.05f);
                }
            }
        }

        float b = GameSettings.Brightness;
        if (color != null)
        {
            color.postExposure.value = 0.5f + (b - 1f) * 1.6f + ExposureBias;
            color.saturation.value = -10f - uSmooth * 42f;
            color.contrast.value = 14f + uSmooth * 14f;
        }
        if (vignette != null) vignette.intensity.value = 0.34f + uSmooth * 0.32f;
        if (bloom != null) bloom.intensity.value = 0.55f + BloomBias + (state == State.Finale ? 0.2f : 0f);
        if (grain != null) { grain.active = GameSettings.Grain; grain.intensity.value = 0.18f + uSmooth * 0.45f; }
        if (chroma != null) { chroma.active = GameSettings.Grain; chroma.intensity.value = uSmooth * 0.6f; }
        float wobble = GameSettings.CameraShake ? 1f : 0f;
        if (lens != null) lens.intensity.value = -wobble * uSmooth * 0.22f * (0.7f + 0.3f * Mathf.Sin(Time.time * 1.7f));
        RenderSettings.fogDensity = baseFog * fogMul * FogScale * (1f + uSmooth * 0.3f);
        float fov = state == State.Intro ? 68f : GameSettings.Fov;
        if (cam != null) cam.fieldOfView = fov + FovBias + wobble * Mathf.Sin(Time.time * 1.4f) * uSmooth * 2.2f;
    }
}
