using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

public interface IPersist
{
    string PersistCapture();
    void PersistRestore(string data);
}

[Serializable]
public class SaveEntry
{
    public string id;
    public string data;
}

[Serializable]
public class SaveData
{
    public int version;
    public string stamp;
    public float px, py, pz, yaw, pitch;
    public bool hasLantern, lanternOn, gateOpen;
    public float oil, playTime;
    public float oilUsed, distance;
    public int blackouts;
    public float cx, cy, cz, cyaw;
    public List<string> items = new List<string>();
    public List<string> notes = new List<string>();
    public List<string> zones = new List<string>();
    public List<SaveEntry> world = new List<SaveEntry>();
}

public static class SaveSystem
{
    public const string Gone = "~";
    const int Version = 1;
    const string FileName = "hollowtide_save.json";

    class Slot
    {
        public string id;
        public MonoBehaviour behaviour;
    }

    static readonly List<Slot> slots = new List<Slot>();
    static Transform indexedRoot;
    static int existsState = -1;

    static string MainPath { get { return Path.Combine(Application.persistentDataPath, FileName); } }
    static string BackupPath { get { return MainPath + ".bak"; } }
    static string TempPath { get { return MainPath + ".tmp"; } }

    public static bool Exists()
    {
        if (existsState < 0)
        {
            try { existsState = (File.Exists(MainPath) || File.Exists(BackupPath)) ? 1 : 0; }
            catch (Exception) { existsState = 0; }
        }
        return existsState == 1;
    }

    static string GroupOf(Transform t, Transform root)
    {
        var cur = t;
        while (cur.parent != null && cur.parent != root) cur = cur.parent;
        return cur.name;
    }

    public static void Index()
    {
        var root = World.Root;
        if (root == null)
        {
            slots.Clear();
            indexedRoot = null;
            return;
        }
        if (indexedRoot == root) return;
        indexedRoot = root;
        slots.Clear();
        var counts = new Dictionary<string, int>();
        var found = root.GetComponentsInChildren<IPersist>(true);
        for (int i = 0; i < found.Length; i++)
        {
            var mb = found[i] as MonoBehaviour;
            if (mb == null) continue;
            Vector3 p = mb.transform.position;
            string key = mb.GetType().Name + "@" + GroupOf(mb.transform, root) + "@"
                       + Mathf.RoundToInt(p.x * 10f) + "," + Mathf.RoundToInt(p.y * 10f) + "," + Mathf.RoundToInt(p.z * 10f);
            int n;
            counts.TryGetValue(key, out n);
            counts[key] = n + 1;
            var slot = new Slot();
            slot.id = n == 0 ? key : key + "#" + n;
            slot.behaviour = mb;
            slots.Add(slot);
        }
    }

    static List<SaveEntry> CaptureWorld()
    {
        var list = new List<SaveEntry>();
        for (int i = 0; i < slots.Count; i++)
        {
            var e = new SaveEntry();
            e.id = slots[i].id;
            var mb = slots[i].behaviour;
            if (mb == null) e.data = Gone;
            else e.data = ((IPersist)mb).PersistCapture();
            list.Add(e);
        }
        return list;
    }

    public static bool Save()
    {
        var gm = GameManager.I;
        if (gm == null || !gm.CanSave || World.Root == null) return false;
        try
        {
            Index();
            var d = gm.CaptureState();
            d.version = Version;
            d.stamp = DateTime.UtcNow.ToString("o");
            d.world = CaptureWorld();
            d.zones = World.CaptureZones();
            string json = JsonUtility.ToJson(d);
            string path = MainPath;
            File.WriteAllText(TempPath, json);
            if (File.Exists(path)) File.Copy(path, BackupPath, true);
            File.Copy(TempPath, path, true);
            File.Delete(TempPath);
            existsState = 1;
            return true;
        }
        catch (Exception ex)
        {
            Debug.LogWarning("Hollowtide save failed: " + ex.Message);
            return false;
        }
    }

    static SaveData Read(string path)
    {
        try
        {
            if (!File.Exists(path)) return null;
            var d = JsonUtility.FromJson<SaveData>(File.ReadAllText(path));
            if (d == null || d.version < 1 || d.version > Version) return null;
            if (d.items == null) d.items = new List<string>();
            if (d.notes == null) d.notes = new List<string>();
            if (d.zones == null) d.zones = new List<string>();
            if (d.world == null) d.world = new List<SaveEntry>();
            return d;
        }
        catch (Exception)
        {
            return null;
        }
    }

    public static SaveData Load()
    {
        var d = Read(MainPath);
        if (d == null) d = Read(BackupPath);
        return d;
    }

    public static void Delete()
    {
        try
        {
            if (File.Exists(MainPath)) File.Delete(MainPath);
            if (File.Exists(BackupPath)) File.Delete(BackupPath);
            if (File.Exists(TempPath)) File.Delete(TempPath);
        }
        catch (Exception ex)
        {
            Debug.LogWarning("Hollowtide save delete failed: " + ex.Message);
        }
        existsState = 0;
    }

    public static void RestoreWorld(SaveData d)
    {
        Index();
        var map = new Dictionary<string, string>();
        for (int i = 0; i < d.world.Count; i++) map[d.world[i].id] = d.world[i].data;
        for (int i = 0; i < slots.Count; i++)
        {
            string v;
            if (!map.TryGetValue(slots[i].id, out v)) continue;
            var mb = slots[i].behaviour;
            if (mb == null) continue;
            if (v == Gone)
            {
                UnityEngine.Object.Destroy(mb.gameObject);
                continue;
            }
            try
            {
                ((IPersist)mb).PersistRestore(v);
            }
            catch (Exception ex)
            {
                Debug.LogWarning("Hollowtide restore failed for " + slots[i].id + ": " + ex.Message);
            }
        }
        World.RestoreZones(d.zones);
    }

    public static void SilenceSfx()
    {
        var ad = AudioDirector.I;
        if (ad == null) return;
        var sources = ad.GetComponentsInChildren<AudioSource>(true);
        for (int i = 0; i < sources.Length; i++)
            if (sources[i].gameObject.name.StartsWith("Sfx")) sources[i].Stop();
    }
}
