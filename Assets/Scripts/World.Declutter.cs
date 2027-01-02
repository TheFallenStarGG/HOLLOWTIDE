using System.Collections.Generic;
using UnityEngine;

public static partial class World
{
    static void Declutter()
    {
        var dressing = Root.Find("Dressing");
        if (dressing == null) return;
        Physics.SyncTransforms();
        foreach (var name in new[] { "Shrubs", "Logs", "Rocks", "Trees" })
        {
            var group = FindDeep(dressing, name);
            if (group == null) continue;
            var items = new List<Collider>(group.GetComponentsInChildren<Collider>());
            foreach (var item in items)
                if (Buried(item)) item.gameObject.SetActive(false);
        }
    }

    static Transform FindDeep(Transform t, string name)
    {
        if (t.name == name) return t;
        foreach (Transform child in t)
        {
            var found = FindDeep(child, name);
            if (found != null) return found;
        }
        return null;
    }

    static bool Buried(Collider item)
    {
        if (!item.enabled || !item.gameObject.activeInHierarchy) return false;
        foreach (var other in Physics.OverlapBox(item.bounds.center, item.bounds.extents, Quaternion.identity, Physics.AllLayers, QueryTriggerInteraction.Ignore))
        {
            if (other == item || other.transform.IsChildOf(item.transform)) continue;
            if (other.transform.parent != null && other.transform.parent.name.StartsWith("Chunk_")) continue;
            if (other.name.StartsWith("Chunk_")) continue;
            Vector3 direction;
            float depth;
            if (Physics.ComputePenetration(item, item.transform.position, item.transform.rotation, other, other.transform.position, other.transform.rotation, out direction, out depth) && depth > 0.15f)
                return true;
        }
        return false;
    }
}
