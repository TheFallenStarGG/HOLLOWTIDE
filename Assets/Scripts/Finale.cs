using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public static class FinaleDirector
{
    static float Bearing(Vector3 from, Vector3 to)
    {
        Vector3 d = to - from; d.y = 0f;
        return Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg;
    }

    public static IEnumerator Run(LampAssembly a)
    {
        var gm = GameManager.I;
        var pl = gm.player;
        gm.BeginFinale();
        pl.Cinema = true;
        pl.CineSpeed = 0.7f;
        pl.CineYaw = Bearing(pl.transform.position, a.transform.position);
        pl.CinePitch = 8f;

        AudioDirector.Play2D("ignite", 1f);
        if (a.flameVisual != null) a.flameVisual.SetActive(true);
        if (a.lampLight != null) { a.lampLight.enabled = true; a.lampLight.intensity = 0f; }
        for (float t = 0f; t < 1f; t += Time.deltaTime / 3.5f)
        {
            if (a.lampLight != null) a.lampLight.intensity = Mathf.Lerp(0f, 6f, t);
            gm.BloomBias = t * 0.5f;
            pl.CineShake = t * 0.4f;
            gm.FovBias = -t * 6f;
            yield return null;
        }
        gm.PlayHum();
        yield return new WaitForSeconds(1.2f);

        if (a.beamRoot != null)
        {
            a.beamRoot.gameObject.SetActive(true);
            foreach (var bl in a.beamRoot.GetComponentsInChildren<Light>(true)) bl.enabled = true;
        }
        a.turning = true;
        gm.StartFogThin(3.5f);
        World.LightAllLamps();

        var figs = new List<Drowned>();
        if (a.figures != null) figs.AddRange(a.figures);
        Vector3 center = a.towerPos;
        figs.Sort((u, v) => (u.restPos - center).sqrMagnitude.CompareTo((v.restPos - center).sqrMagnitude));

        Vector3 mid = figs.Count > 0 ? figs[figs.Count / 2].restPos : center + Vector3.forward * 60f;
        pl.CineYaw = Bearing(pl.transform.position, mid);
        pl.CinePitch = -3f;
        pl.CineSpeed = 0.5f;
        for (int i = 0; i < figs.Count; i++) figs[i].Reveal(i * 0.12f);
        yield return new WaitForSeconds(5f);
        gm.ShowCaption("THE LIGHT IS LIT", "Something answers.", 6f);
        AudioDirector.Play2D("voice0", 0.5f);
        yield return new WaitForSeconds(4f);

        if (TideFigures.I != null) TideFigures.I.ShowAll(center);
        foreach (var w in Object.FindObjectsOfType<Watcher>())
        {
            Vector3 d = center - w.transform.position; d.y = 0f;
            if (d.sqrMagnitude > 0.01f) w.transform.rotation = Quaternion.LookRotation(d);
        }
        pl.CineSpeed = 1.5f;
        float sweep = 0f;
        while (sweep < 13f)
        {
            sweep += Time.deltaTime;
            pl.CineYaw += 7f * Time.deltaTime;
            gm.FovBias = Mathf.Lerp(-6f, 2f, sweep / 13f);
            yield return null;
        }

        gm.Say("They are not cold.", 5f);
        AudioDirector.Play2D("voice1", 0.5f);
        for (int i = 0; i < figs.Count; i++) figs[i].LookUp(Random.value * 3f);
        pl.CineSpeed = 0.5f;
        pl.CinePitch = 15f;
        for (float t = 0f; t < 1f; t += Time.deltaTime / 9f)
        {
            gm.FovBias = Mathf.Lerp(2f, 8f, t);
            pl.CineShake = Mathf.Lerp(0.4f, 0.1f, t);
            yield return null;
        }

        AudioDirector.Play2D("bell", 0.9f);
        gm.Say("They only wanted to know where we were.", 5f);
        a.turnSpeed = 6f;
        for (int i = 0; i < figs.Count; i++) figs[i].Sink(i * 0.06f);
        if (TideFigures.I != null) TideFigures.I.HideAll(8f);
        pl.CinePitch = -10f;
        for (float t = 0f; t < 1f; t += Time.deltaTime / 10f)
        {
            gm.FovBias = Mathf.Lerp(8f, 0f, t);
            pl.CineShake = Mathf.Lerp(0.1f, 0f, t);
            yield return null;
        }

        yield return gm.FadeTo(1f, 3.5f);
        gm.CompleteLevel();
        yield return new WaitForSeconds(0.5f);
        yield return gm.FadeTo(0f, 1.5f);
    }
}
