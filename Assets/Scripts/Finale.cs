using System.Collections;
using UnityEngine;

public static class FinaleDirector
{
    static GameObject rig;

    public static IEnumerator Run(LampAssembly a)
    {
        Abort();
        rig = new GameObject("FinaleRig");
        rig.AddComponent<FinaleRig>().Begin(a);
        yield break;
    }

    public static void Abort()
    {
        if (rig == null) return;
        Object.Destroy(rig);
        rig = null;
    }
}

public class FinaleRig : MonoBehaviour
{
    const float DoorLocalAngle = 345f;
    const float WorldYaw = 165f;
    const float Floor = 24f;

    GameManager gm;
    PlayerController pl;
    LampAssembly lamp;
    Beast beast;
    AudioSource behind, below, scream;
    Vector3 tower, outDir, sideDir;
    float yaw, pitch;

    public void Begin(LampAssembly a)
    {
        lamp = a;
        gm = GameManager.I;
        pl = gm.player;
        StartCoroutine(Sequence());
    }

    AudioSource Source(string name, AudioClip clip)
    {
        var g = new GameObject(name);
        g.transform.SetParent(transform, false);
        var s = g.AddComponent<AudioSource>();
        s.clip = clip;
        s.playOnAwake = false;
        s.spatialBlend = 1f;
        s.spread = 0f;
        s.dopplerLevel = 0f;
        s.rolloffMode = AudioRolloffMode.Linear;
        s.minDistance = 4f;
        s.maxDistance = 30f;
        return s;
    }

    void Apply()
    {
        pl.SetLook(yaw, pitch);
    }

    static float Ease(float t) { t = Mathf.Clamp01(t); return t * t * (3f - 2f * t); }

    IEnumerator Turn(float toYaw, float toPitch, float duration)
    {
        float y0 = yaw, p0 = pitch;
        for (float t = 0f; t < 1f; t += Time.deltaTime / duration)
        {
            float e = Ease(t);
            yaw = Mathf.LerpAngle(y0, toYaw, e);
            pitch = Mathf.Lerp(p0, toPitch, e);
            Apply();
            yield return null;
        }
        yaw = toYaw;
        pitch = toPitch;
        Apply();
    }

    IEnumerator Hold(float duration)
    {
        float y0 = yaw, p0 = pitch;
        for (float t = 0f; t < duration; t += Time.deltaTime)
        {
            yaw = y0 + (Mathf.PerlinNoise(t * 0.7f, 3f) - 0.5f) * 2.4f;
            pitch = p0 + (Mathf.PerlinNoise(5f, t * 0.6f) - 0.5f) * 1.8f;
            Apply();
            yield return null;
        }
        yaw = y0;
        pitch = p0;
        Apply();
    }

    Vector3 Around(float localAngle, float radius, float height)
    {
        Quaternion q = lamp.transform.parent.rotation * Quaternion.Euler(0f, localAngle, 0f);
        return tower + q * Vector3.forward * radius + Vector3.up * height;
    }

    IEnumerator Walk(Vector3[] path, float speed, string surface)
    {
        float step = 0f;
        for (int i = 0; i < path.Length; i++)
        {
            Vector3 from = pl.transform.position, to = path[i];
            float dist = Vector3.Distance(from, to);
            if (dist < 0.02f) continue;
            float dur = dist / speed;
            Vector3 flat = to - from;
            flat.y = 0f;
            float face = Mathf.Atan2(flat.x, flat.z) * Mathf.Rad2Deg;
            for (float t = 0f; t < 1f; t += Time.deltaTime / dur)
            {
                Vector3 before = pl.transform.position;
                pl.transform.position = Vector3.Lerp(from, to, t);
                step += Vector3.Distance(before, pl.transform.position);
                if (step > 1.25f)
                {
                    step = 0f;
                    AudioDirector.Play2D("step_" + surface, 0.4f, Random.Range(0.9f, 1.08f));
                }
                if (flat.sqrMagnitude > 0.01f) yaw = Mathf.LerpAngle(yaw, face, Time.deltaTime * 5f);
                pitch = Mathf.Lerp(pitch, 4f, Time.deltaTime * 3f);
                Apply();
                yield return null;
            }
            pl.transform.position = to;
        }
    }

    IEnumerator Sequence()
    {
        gm.BeginFinale();
        var audio = AudioDirector.I;
        if (audio != null) audio.Quiet = true;
        tower = lamp.towerPos;
        Quaternion towerRot = lamp.transform.parent.rotation;
        outDir = towerRot * Quaternion.Euler(0f, DoorLocalAngle, 0f) * Vector3.forward;
        sideDir = Vector3.Cross(Vector3.up, outDir);

        behind = Source("Behind", BeastAudio.Scratch(5.2f, 41, 0.05f, "Beast/scratch_long"));
        below = Source("Below", BeastAudio.Scratch(2.2f, 77, 0.038f, "Beast/scratch_short"));
        scream = Source("Scream", BeastAudio.Shriek());
        scream.spatialBlend = 0f;
        var breath = Source("Breath", BeastAudio.Breath());
        breath.loop = true;
        breath.volume = 0f;

        var cc = pl.GetComponent<CharacterController>();
        cc.enabled = false;
        pl.Cinema = true;
        pl.CineSpeed = 30f;
        pl.LanternOn = false;
        pl.SetLanternVisible(false);
        yaw = pl.Yaw;
        pitch = 0f;

        Vector3 toLamp = lamp.transform.position - pl.transform.position;
        float lampYaw = Mathf.Atan2(toLamp.x, toLamp.z) * Mathf.Rad2Deg;
        AudioDirector.Play2D("ignite", 1f);
        if (lamp.flameVisual != null) lamp.flameVisual.SetActive(true);
        if (lamp.lampLight != null) { lamp.lampLight.enabled = true; lamp.lampLight.intensity = 0f; }
        StartCoroutine(Turn(lampYaw, 2f, 1.2f));
        for (float t = 0f; t < 1f; t += Time.deltaTime / 3f)
        {
            if (lamp.lampLight != null) lamp.lampLight.intensity = Mathf.Lerp(0f, 6f, t);
            gm.BloomBias = t * 0.4f;
            gm.FovBias = -Mathf.Sin(t * Mathf.PI) * 5f;
            yield return null;
        }
        gm.FovBias = 0f;
        if (lamp.beamRoot != null)
        {
            lamp.beamRoot.gameObject.SetActive(true);
            foreach (var l in lamp.beamRoot.GetComponentsInChildren<Light>(true)) l.enabled = true;
        }
        lamp.turning = true;
        AudioDirector.Play2D("ladder", 0.5f, 0.6f);
        gm.StartFogThin(2.5f);
        yield return Hold(1.2f);

        Vector3 rel = Quaternion.Inverse(towerRot) * (pl.transform.position - tower);
        float startAngle = Mathf.Atan2(rel.x, rel.z) * Mathf.Rad2Deg;
        float m0 = Mathf.Repeat(startAngle - 319f, 360f);
        if (m0 > 275f) m0 = 0f;
        float m1 = Mathf.Repeat(DoorLocalAngle - 319f, 360f);
        var route = new Vector3[10];
        for (int i = 0; i < 8; i++) route[i] = Around(319f + Mathf.Lerp(m0, m1, i / 7f), 1.22f, Floor);
        route[8] = Around(DoorLocalAngle, 2.2f, Floor);
        route[9] = route[8];
        float fadeFrom = audio != null ? audio.Intensity : 0f;
        StartCoroutine(Silence(audio, fadeFrom, 6f));
        yield return Walk(route, 1.3f, "wood");

        yield return Turn(WorldYaw, 3f, 0.6f);
        if (lamp.galleryDoor != null)
        {
            AudioDirector.Play("door_open", lamp.galleryDoor.position, 0.8f, 0.85f);
            Quaternion shut = lamp.galleryDoor.localRotation;
            for (float t = 0f; t < 1f; t += Time.deltaTime / 1.5f)
            {
                lamp.galleryDoor.localRotation = shut * Quaternion.Euler(0f, -105f * Ease(t), 0f);
                yield return null;
            }
        }
        yield return Walk(new[] { Around(DoorLocalAngle, 3.75f, Floor) }, 1.1f, "stone");

        yield return Turn(WorldYaw, 8f, 0.8f);
        yield return Hold(0.9f);
        yield return Turn(WorldYaw - 58f, 10f, 1.7f);
        yield return Hold(0.6f);
        yield return Turn(WorldYaw + 55f, 6f, 2.4f);
        yield return Hold(0.5f);
        yield return Turn(WorldYaw + 4f, -6f, 1.3f);
        yield return Turn(WorldYaw, 5f, 1f);

        yield return Hold(5f);

        behind.transform.position = pl.transform.position - outDir * 1.6f + sideDir * 1.3f + Vector3.up * 1.2f;
        behind.volume = 1f;
        behind.Play();
        yield return Hold(1.5f);
        yield return Turn(WorldYaw + 11f, 4f, 1.6f);
        yield return Hold(Mathf.Max(0.1f, behind.clip.length - 3.1f));

        yield return Turn(WorldYaw + 180f, 2f, 0.34f);
        behind.Stop();
        yield return Hold(1.1f);
        yield return Turn(WorldYaw + 150f, 0f, 0.55f);
        yield return Hold(0.5f);
        yield return Turn(WorldYaw + 208f, 5f, 0.8f);
        yield return Hold(1.2f);

        SpawnBeast();
        below.transform.position = pl.transform.position + outDir * 1.6f - sideDir * 0.8f - Vector3.up * 1.5f;
        below.volume = 1f;
        below.Play();
        yield return Hold(1.1f);
        yield return Turn(WorldYaw, 14f, 1.5f);

        Vector3 stand = pl.transform.position;
        Vector3 lean = Around(DoorLocalAngle, 4.9f, Floor - 0.3f);
        Vector3 eye = lean + Vector3.up * 1.62f;
        Vector3 look = beast.transform.position - eye;
        float downPitch = Mathf.Atan2(-look.y, new Vector2(look.x, look.z).magnitude) * Mathf.Rad2Deg + 8f;
        float p0 = pitch;
        breath.transform.position = beast.transform.position;
        breath.Play();
        for (float t = 0f; t < 1f; t += Time.deltaTime / 2.1f)
        {
            float e = Ease(t);
            pl.transform.position = Vector3.Lerp(stand, lean, e);
            yaw = WorldYaw;
            pitch = Mathf.Lerp(p0, downPitch, e * e);
            breath.volume = e * 0.55f;
            Apply();
            yield return null;
        }
        pl.transform.position = lean;
        pitch = downPitch;
        Apply();

        for (float t = 0f; t < 1.15f; t += Time.deltaTime)
        {
            gm.FovBias = -Ease(t / 1.15f) * 9f;
            if (t > 0.55f && t - Time.deltaTime <= 0.55f) beast.Blink();
            yield return null;
        }

        Vector3 a0 = beast.transform.position;
        Vector3 a1 = a0 + Vector3.up * 0.55f;
        breath.Stop();
        scream.volume = 0.8f;
        scream.Play();
        beast.Reach(1, Edge(1f), 0.55f);
        AudioDirector.Play("knock", a0, 1f, 0.55f, 30f);
        for (float t = 0f; t < 1f; t += Time.deltaTime / 0.75f)
        {
            float e = Ease(t);
            beast.transform.position = Vector3.Lerp(a0, a1, e);
            beast.Open = Mathf.Lerp(0.06f, 0.3f, e);
            beast.Squint = Mathf.Lerp(0.75f, 1.05f, e);
            yield return null;
        }

        Vector3 dip = a1 - Vector3.up * 0.35f + outDir * 0.1f;
        for (float t = 0f; t < 1f; t += Time.deltaTime / 0.22f)
        {
            beast.transform.position = Vector3.Lerp(a1, dip, Ease(t));
            beast.Open = Mathf.Lerp(0.3f, 0.08f, t);
            beast.Pupil = Mathf.Lerp(0.2f, 0.06f, t);
            beast.Tremble = 1.5f;
            yield return null;
        }

        Transform cam = beast.Watch;
        beast.Reach(0, cam.position - sideDir * 1.3f - Vector3.up * 0.9f, 0.3f);
        beast.Reach(1, cam.position + sideDir * 1.3f - Vector3.up * 0.9f, 0.34f);
        for (float t = 0f; t < 1f; t += Time.deltaTime / 0.36f)
        {
            float e = t * t * t;
            Vector3 target = cam.position + cam.forward * 1.15f;
            beast.transform.position = Vector3.Lerp(dip, target, e);
            Face(1f);
            beast.Open = Mathf.Lerp(0.08f, 1f, Mathf.Clamp01(t * 1.5f));
            beast.Squint = 1.15f;
            pl.CineShake = t * 2.5f;
            gm.FovBias = Mathf.Lerp(-9f, 8f, e);
            yield return null;
        }

        for (float t = 0f; t < 0.38f; t += Time.deltaTime)
        {
            beast.transform.position = cam.position + cam.forward * Mathf.Lerp(1.15f, 1f, t / 0.38f);
            Face(1f);
            pl.CineShake = 3f;
            yield return null;
        }

        TouchControls.I.SetFade(1f);
        TouchControls.I.ShowCaption("", "", 0.01f);
        scream.Stop();
        Destroy(beast.gameObject);
        pl.CineShake = 0f;
        pl.Frozen = true;
        gm.FovBias = 0f;
        gm.BloomBias = 0f;
        lamp.turning = false;

        yield return EndCard.Play(transform);
        gm.CompleteLevel();
        TouchControls.I.SetFade(1f);
        var card = transform.Find("EndCard");
        if (card != null) Destroy(card.gameObject);
        yield return gm.FadeTo(0f, 1.5f);
        FinaleDirector.Abort();
    }

    IEnumerator Silence(AudioDirector audio, float from, float duration)
    {
        if (audio == null) yield break;
        for (float t = 0f; t < 1f; t += Time.deltaTime / duration)
        {
            audio.Intensity = Mathf.Lerp(from, 0f, Ease(t));
            yield return null;
        }
        audio.Intensity = 0f;
    }

    static float WallRadius(float localHeight) { return Mathf.Lerp(5.2f, 3.5f, localHeight / 24f); }

    Vector3 Grip(float side, float worldY)
    {
        float r = WallRadius(worldY - tower.y) + 0.24f;
        Vector3 across = Vector3.Cross(Vector3.up, -outDir).normalized * side;
        float lateral = 2.1f;
        float depth = Mathf.Sqrt(Mathf.Max(0f, r * r - lateral * lateral));
        return new Vector3(tower.x, worldY, tower.z) + outDir * depth + across * lateral;
    }

    Vector3 Edge(float side)
    {
        float r = 4.55f, lateral = 1.5f;
        Vector3 across = Vector3.Cross(Vector3.up, -outDir).normalized * side;
        float depth = Mathf.Sqrt(r * r - lateral * lateral);
        return new Vector3(tower.x, tower.y + Floor - 0.22f, tower.z) + outDir * depth + across * lateral;
    }

    void SpawnBeast()
    {
        beast = Beast.Create(transform);
        beast.Watch = gm.cam.transform;
        Vector3 pos = Around(DoorLocalAngle, 5.3f, 20.9f);
        beast.transform.position = pos;
        beast.SetOutward(outDir);
        beast.Grip(0, Edge(-1f));
        beast.Grip(1, Grip(1f, pos.y + 0.6f));
        Vector3 eye = Around(DoorLocalAngle, 4.9f, Floor + 1.32f);
        beast.transform.rotation = Quaternion.LookRotation(eye - pos, outDir);
    }

    void Face(float amount)
    {
        Transform cam = beast.Watch;
        Quaternion want = Quaternion.LookRotation(cam.position - beast.transform.position, cam.up);
        beast.transform.rotation = Quaternion.Slerp(beast.transform.rotation, want, amount * Time.deltaTime * 14f);
    }

    void OnDestroy()
    {
        var audio = AudioDirector.I;
        if (audio != null) audio.Quiet = false;
        if (pl != null && lamp != null)
        {
            pl.Cinema = false;
            pl.CineShake = 0f;
            var cc = pl.GetComponent<CharacterController>();
            if (cc != null && !cc.enabled)
            {
                pl.transform.position = Around(DoorLocalAngle, 2.1f, Floor + 0.05f);
                cc.enabled = true;
            }
        }
    }
}
