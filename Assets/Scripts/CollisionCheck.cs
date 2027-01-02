#if HOLLOWTIDE_CHECK
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEngine;

public class CollisionCheck : MonoBehaviour
{
    const float Radius = 0.32f, Fit = 0.3f, Height = 1.8f, Crouch = 1.1f, StepUp = 0.44f, MaxDrop = 3.5f, Cell = 0.25f;
    const int MaxNodes = 1500000;

    readonly List<Vector3> nodes = new List<Vector3>();
    readonly List<List<int>> back = new List<List<int>>();
    readonly Dictionary<Vector3Int, int> index = new Dictionary<Vector3Int, int>();
    readonly Dictionary<string, int> headCount = new Dictionary<string, int>();
    readonly Dictionary<string, Vector3> headAt = new Dictionary<string, Vector3>();
    readonly Collider[] buffer = new Collider[32];
    readonly StringBuilder report = new StringBuilder();
    bool failed, done;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Boot()
    {
        new GameObject("CollisionCheck").AddComponent<CollisionCheck>();
    }

    IEnumerator Start()
    {
        Application.logMessageReceived += OnLog;
        GameSettings.Apply();
        var gm = new GameObject("GameManager").AddComponent<GameManager>();
        gm.enabled = false;
        GameManager.I = gm;
        yield return World.Build(null);
        yield return new WaitForFixedUpdate();
        try
        {
            OpenEverything();
            Physics.SyncTransforms();
            Overlaps();
            Walk();
        }
        catch (Exception e)
        {
            report.AppendLine("CHECK CRASHED: " + e);
        }
        Finish();
    }

    void Update()
    {
        if (!done && (failed || Time.realtimeSinceStartup > 900f))
        {
            report.AppendLine("CHECK DID NOT FINISH, see player.log");
            Finish();
        }
    }

    void OnLog(string message, string stack, LogType type)
    {
        if (type != LogType.Exception) return;
        report.AppendLine("EXCEPTION: " + message + "\n" + stack);
        if (stack.Contains("World.")) failed = true;
    }

    void Finish()
    {
        done = true;
        string path = Environment.GetEnvironmentVariable("COLLISION_OUT");
        File.WriteAllText(string.IsNullOrEmpty(path) ? "collision-report.txt" : path, report.ToString());
        Application.Quit(0);
    }

    static void Disable(Transform t)
    {
        if (t == null) return;
        foreach (var c in t.GetComponentsInChildren<Collider>()) c.enabled = false;
    }

    void OpenEverything()
    {
        foreach (var d in FindObjectsOfType<Door>())
        {
            Disable(d.leafA);
            Disable(d.leafB);
            if (d.chain != null) Disable(d.chain.transform);
            Disable(d.transform);
        }
        foreach (var b in FindObjectsOfType<Barricade>()) Disable(b.transform);
        foreach (var t in FindObjectsOfType<Transform>())
            if (t.name == "GalleryDoor") Disable(t);
    }

    static string PathOf(Transform t)
    {
        string s = t.name;
        for (var p = t.parent; p != null && p.name != "World"; p = p.parent) s = p.name + "/" + s;
        return s;
    }

    static string At(Vector3 p)
    {
        return "(" + p.x.ToString("0.0") + ", " + p.y.ToString("0.0") + ", " + p.z.ToString("0.0") + ")";
    }

    void Overlaps()
    {
        var found = new List<KeyValuePair<float, string>>();
        var seen = new HashSet<long>();
        foreach (var a in FindObjectsOfType<Collider>())
        {
            if (!a.enabled || a.isTrigger) continue;
            Vector3 size = a.bounds.size;
            if (size.x * size.y * size.z > 2f) continue;
            foreach (var b in Physics.OverlapBox(a.bounds.center, a.bounds.extents, Quaternion.identity, Physics.AllLayers, QueryTriggerInteraction.Ignore))
            {
                if (a == b) continue;
                int i = a.GetInstanceID(), j = b.GetInstanceID();
                long key = ((long)Mathf.Min(i, j) << 32) ^ (uint)Mathf.Max(i, j);
                if (!seen.Add(key)) continue;
                if (Intended(PathOf(a.transform), PathOf(b.transform))) continue;
                Vector3 dir;
                float depth;
                if (Physics.ComputePenetration(a, a.transform.position, a.transform.rotation, b, b.transform.position, b.transform.rotation, out dir, out depth) && depth > 0.08f)
                    found.Add(new KeyValuePair<float, string>(depth, depth.ToString("0.00") + " m  " + PathOf(a.transform) + "  inside  " + PathOf(b.transform) + "  at " + At(a.bounds.center)));
            }
        }
        found.Sort((x, y) => y.Key.CompareTo(x.Key));
        report.AppendLine("== OBJECTS INSIDE OBJECTS: " + found.Count + " (deepest first) ==");
        for (int i = 0; i < found.Count && i < 250; i++) report.AppendLine(found[i].Value);
    }

    bool Free(Vector3 feet, float height, out Collider blocker)
    {
        int n = Physics.OverlapCapsuleNonAlloc(feet + Vector3.up * (Fit + 0.06f), feet + Vector3.up * (height - Fit + 0.04f), Fit, buffer, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
        blocker = n > 0 ? buffer[0] : null;
        return n == 0;
    }

    static bool Overhead(Vector3 feet)
    {
        RaycastHit hit;
        return Physics.SphereCast(feet + Vector3.up * (Crouch - 0.15f), 0.15f, Vector3.up, out hit, Height - Crouch, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore) && hit.normal.y < -0.5f;
    }

    static bool Intended(string a, string b)
    {
        if (a.StartsWith("Terrain/") || b.StartsWith("Terrain/")) return true;
        if (a.Contains("Gable") || b.Contains("Gable") || a.Contains("RoofSolid") || b.Contains("RoofSolid")) return true;
        if (a.Contains("LampFloor") || b.Contains("LampFloor")) return true;
        return a == b && (a.Contains("Wall") || a.Contains("Rim") || a.StartsWith("Marsh/"));
    }

    bool Land(Vector3 from, float x, float z, out Vector3 feet)
    {
        Vector3 origin = new Vector3(x, from.y + StepUp + Radius, z);
        RaycastHit hit;
        feet = Vector3.zero;
        if (!Physics.SphereCast(origin, Fit, Vector3.down, out hit, StepUp + MaxDrop + Radius, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore)) return false;
        feet = new Vector3(x, origin.y - hit.distance - Fit, z);
        return feet.y > -1.1f;
    }

    int Node(Vector3 feet, Queue<int> queue)
    {
        var key = new Vector3Int(Mathf.RoundToInt(feet.x / Cell), Mathf.RoundToInt(feet.y / 0.4f), Mathf.RoundToInt(feet.z / Cell));
        int id;
        if (index.TryGetValue(key, out id)) return id;
        id = nodes.Count;
        index[key] = id;
        nodes.Add(feet);
        back.Add(new List<int>(4));
        queue.Enqueue(id);
        return id;
    }

    void Walk()
    {
        var climbs = FindObjectsOfType<ClimbLink>();
        var queue = new Queue<int>();
        Vector3 start;
        if (!Land(GameManager.TitlePos + Vector3.up, GameManager.TitlePos.x, GameManager.TitlePos.z, out start))
        {
            report.AppendLine("No floor under the start position");
            return;
        }
        Node(start, queue);
        while (queue.Count > 0 && nodes.Count < MaxNodes)
        {
            int from = queue.Dequeue();
            Vector3 p = nodes[from];
            for (int dx = -1; dx <= 1; dx++)
                for (int dz = -1; dz <= 1; dz++)
                {
                    if (dx == 0 && dz == 0) continue;
                    float x = (Mathf.RoundToInt(p.x / Cell) + dx) * Cell, z = (Mathf.RoundToInt(p.z / Cell) + dz) * Cell;
                    if (Mathf.Abs(x) > 220f || z < -80f || z > 300f) continue;
                    Vector3 next;
                    if (!Land(p, x, z, out next) || next.y - p.y > StepUp) continue;
                    Collider blocker;
                    if (!Free(next, Height, out blocker))
                    {
                        Collider low;
                        if (Free(next, Crouch, out low) && Overhead(next))
                        {
                            string name = PathOf(blocker.transform);
                            int count;
                            headCount.TryGetValue(name, out count);
                            headCount[name] = count + 1;
                            headAt[name] = next;
                        }
                        continue;
                    }
                    int to = Node(next, queue);
                    back[to].Add(from);
                }
            foreach (var c in climbs)
            {
                Bounds b = c.GetComponent<Collider>().bounds;
                if (p.y > b.max.y || p.y < b.min.y - 1.2f) continue;
                Vector3 eye = p + Vector3.up * 1.62f;
                Vector3 aim = b.ClosestPoint(eye) - eye;
                RaycastHit sight;
                if (aim.magnitude > 2.9f || !Physics.SphereCast(eye, 0.09f, aim.normalized, out sight, 2.9f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore) || sight.collider.GetComponentInParent<ClimbLink>() != c) continue;
                Vector3 dest = p.y > c.splitY ? c.bottom : c.top, landed;
                if (Land(dest, dest.x, dest.z, out landed)) back[Node(landed, queue)].Add(from);
            }
        }

        report.AppendLine("\n== LADDERS ==");
        foreach (var c in climbs)
            foreach (var dest in new[] { c.top, c.bottom })
            {
                Collider blocker;
                report.AppendLine((Free(dest, Height, out blocker) ? "ok       " : "BLOCKED by " + PathOf(blocker.transform) + "  ") + At(dest));
            }

        report.AppendLine("\n== LOW CEILINGS (player " + Height + " m does not fit) ==");
        foreach (var kv in headCount)
            if (kv.Value > 2) report.AppendLine(kv.Key + "  " + kv.Value + " spots, for example " + At(headAt[kv.Key]));

        var home = new bool[nodes.Count];
        var reverse = new Queue<int>();
        home[0] = true;
        reverse.Enqueue(0);
        while (reverse.Count > 0)
            foreach (int q in back[reverse.Dequeue()])
                if (!home[q]) { home[q] = true; reverse.Enqueue(q); }

        var traps = new Dictionary<Vector3Int, int>();
        var trapAt = new Dictionary<Vector3Int, Vector3>();
        for (int i = 0; i < nodes.Count; i++)
        {
            if (home[i]) continue;
            var key = Vector3Int.RoundToInt(nodes[i] / 4f);
            int count;
            traps.TryGetValue(key, out count);
            traps[key] = count + 1;
            trapAt[key] = nodes[i];
        }
        report.AppendLine("\n== STUCK SPOTS (can get in, cannot walk back to the start) ==");
        foreach (var kv in traps)
            if (kv.Value > 3) report.AppendLine(At(trapAt[kv.Key]) + "  " + kv.Value + " spots");
        report.AppendLine("\nWalkable spots checked: " + nodes.Count + (nodes.Count >= MaxNodes ? " (LIMIT REACHED, incomplete)" : ""));
    }
}
#endif
