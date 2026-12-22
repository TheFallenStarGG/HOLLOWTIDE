#if HOLLOWTIDE_DEV
using System.Collections;
using UnityEngine;

public partial class GameManager
{
    public void PlayFinaleNow()
    {
        if (transitioning || state != State.Title) return;
        StartCoroutine(PlayFinaleRoutine());
    }

    IEnumerator PlayFinaleRoutine()
    {
        transitioning = true;
        MenuSystem.I.Show(MenuSystem.Page.None);
        yield return FadeTo(1f, 0.5f);
        if (dirty) yield return RebuildWorld();
        dirty = true;
        ResetProgress();
        keepSave = true;
        yield return null;

        var lamp = FindObjectOfType<LampAssembly>();
        if (lamp == null)
        {
            EnterTitle();
            yield return FadeTo(0f, 0.5f);
            transitioning = false;
            yield break;
        }

        state = State.Playing;
        Quaternion spot = lamp.transform.parent.rotation * Quaternion.Euler(0f, 20f, 0f);
        Vector3 pos = lamp.towerPos + spot * Vector3.forward * 1.9f + Vector3.up * 24.05f;
        Vector3 look = lamp.towerPos - pos;
        player.SetPose(pos, Mathf.Atan2(look.x, look.z) * Mathf.Rad2Deg, 0f);
        player.SetLanternVisible(false);
        lamp.PersistRestore("11111");
        lamp.Interact();
        yield return null;
        yield return FadeTo(0f, 0.8f);
        transitioning = false;
    }
}
#endif
