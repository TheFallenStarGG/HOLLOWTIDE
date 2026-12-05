using System.Collections.Generic;

public static partial class World
{
    public static List<string> CaptureZones()
    {
        var list = new List<string>();
        for (int i = 0; i < zones.Count; i++)
            if (zones[i].Once && zones[i].Fired) list.Add(zones[i].Name);
        return list;
    }

    public static void RestoreZones(List<string> names)
    {
        if (names == null) return;
        for (int i = 0; i < zones.Count; i++)
            if (zones[i].Once && names.Contains(zones[i].Name)) zones[i].Fired = true;
    }
}
