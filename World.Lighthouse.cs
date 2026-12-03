using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

// The lighthouse: hollow tapered tower, 96 spiral steps, windows that look over the island, the lamp room, and the finale.
public static partial class World
{
    const float TowerTheta0 = 40f;      // angle of the first step, degrees from the door side
    const int TowerSteps = 96;

    static GameObject MakeFigure(Transform parent, out Transform head)
    {
        var root = new GameObject("Figure");
        root.transform.SetParent(parent, false);
        var dark = Surfaces.Surf("none", new Color(0.035f, 0.045f, 0.055f), 0.35f, 1f, 0f, 0f);
        Cyl(root.transform, new Vector3(0f, 0.95f, 0f), 0.2f, 1.1f, dark);
        Box(root.transform, new Vector3(0f, 1.5f, 0f), new Vector3(0.62f, 0.16f, 0.24f), dark, false);
        Box(root.transform, new Vector3(-0.32f, 1.05f, 0f), new Vector3(0.09f, 0.95f, 0.1f), dark, false);
        Box(root.transform, new Vector3(0.32f, 1.05f, 0f), new Vector3(0.09f, 0.95f, 0.1f), dark, false);
        var pivot = Grp("HeadPivot", root.transform);
        pivot.localPosition = new Vector3(0f, 1.58f, 0f);
        Sph(pivot, new Vector3(0f, 0.14f, 0.02f), 0.14f, dark);
        head = pivot;
        return root;
    }

    static void BuildLighthouse()
    {
        var tower = Grp("Lighthouse", Root);
        float baseY = 11.5f;
        tower.position = new Vector3(6f, baseY, 98f);
        tower.rotation = Quaternion.Euler(0f, 180f, 0f);        // local +Z (the door) faces south, towards the path
        Vector3 center = tower.position;

        // ---- shell with windows beside the stair and a door
        var cuts = new List<MeshKit.Cut>();
        cuts.Add(new MeshKit.Cut(0, 3, 0, 1));
        int[] winSteps = { 16, 36, 56, 76 };
        foreach (int iw in winSteps)
        {
            float ang = Mathf.Repeat(TowerTheta0 + 18f * iw, 360f);
            int seg = Mathf.RoundToInt(ang / 15f) % 24;
            int ring0 = Mathf.FloorToInt(0.25f * (iw + 1)) + 1;
            cuts.Add(new MeshKit.Cut(ring0, ring0 + 2, seg, seg + 1));
        }
        System.Func<int, Color> outer = r =>
            r < 6 ? new Color(0.20f, 0.20f, 0.21f) :
            (r < 12 ? new Color(0.70f, 0.69f, 0.64f) :
            (r < 18 ? new Color(0.42f, 0.06f, 0.05f) : new Color(0.70f, 0.69f, 0.64f)));
        var mesh = MeshKit.TowerShell(5.2f, 3.5f, 0.85f, 24, 24, cuts, outer, new Color(0.40f, 0.38f, 0.34f));
        var shellMat = Surfaces.Surf("plaster", Color.white, 0.1f, 0.7f, 0.8f, 0.025f, true);
        var shell = MeshObj(tower, mesh, Vector3.zero, Quaternion.identity, Vector3.one, shellMat, true);
        Tag(shell, "stone");

        // base floor, newel post, door
        var bf = Cyl(tower, new Vector3(0f, -0.1f, 0f), 4.4f, 0.3f, mStone, true); Tag(bf, "stone");
        var newel = Cyl(tower, new Vector3(0f, 12.1f, 0f), 0.5f, 24.2f, mStoneDark, true); Tag(newel, "stone");
        Vector3 hingeW = tower.TransformPoint(new Vector3(-0.62f, 0f, 4.75f));
        Vector3 alongW = tower.TransformDirection(Vector3.right);
        var door = MakeDoor(tower, hingeW, alongW, 1.2f, 2.9f, mIron, "towerkey", "LOCKED   -   AN IRON DOOR", center);
        door.openAngle = 110f;
        // a few worn steps up to the door and a stone ring around the foot of the tower
        for (int i = 0; i < 3; i++)
        {
            var st = Box(tower, new Vector3(0f, -0.1f - i * 0.12f + 0.12f, 5.6f + i * 0.5f), new Vector3(2.2f, 0.12f, 0.5f), mStone, true);
            Tag(st, "stone");
        }

        // ---- spiral stair
        for (int i = 0; i < TowerSteps; i++)
        {
            float a = (TowerTheta0 + 18f * i) * Mathf.Deg2Rad;
            Vector3 dir = new Vector3(Mathf.Sin(a), 0f, Mathf.Cos(a));
            Vector3 c = dir * 1.55f + Vector3.up * (0.25f * (i + 1) - 0.11f);
            var s = Prim(PrimitiveType.Cube, tower, c, new Vector3(0.6f, 0.22f, 1.8f), Quaternion.LookRotation(dir), mWoodMid, true);
            Tag(s, "stone");
            if (i % 4 == 0) Prim(PrimitiveType.Cube, tower, dir * 2.3f + Vector3.up * (0.25f * (i + 1) - 0.5f), new Vector3(0.1f, 0.8f, 0.1f), Quaternion.LookRotation(dir), mIron, false);
        }

        // ---- lamp room floor (a ring of wedges with the stair opening left out)
        for (int k = 0; k < 20; k++)
        {
            if (k >= 8 && k <= 15) continue;
            float a = (TowerTheta0 + 18f * k) * Mathf.Deg2Rad;
            Vector3 dir = new Vector3(Mathf.Sin(a), 0f, Mathf.Cos(a));
            var w = Prim(PrimitiveType.Cube, tower, dir * 1.65f + Vector3.up * 23.85f, new Vector3(1.15f, 0.3f, 3.3f), Quaternion.LookRotation(dir), mWoodDark, true);
            Tag(w, "wood");
        }
        // gallery ring outside the glass
        for (int k = 0; k < 24; k++)
        {
            float a = k * 15f * Mathf.Deg2Rad;
            Vector3 dir = new Vector3(Mathf.Sin(a), 0f, Mathf.Cos(a));
            Prim(PrimitiveType.Cube, tower, dir * 3.95f + Vector3.up * 23.9f, new Vector3(1.05f, 0.2f, 0.95f), Quaternion.LookRotation(dir), mIron, false);
            if (k % 2 == 0) Prim(PrimitiveType.Cube, tower, dir * 4.3f + Vector3.up * 24.5f, new Vector3(0.05f, 1.0f, 0.05f), Quaternion.identity, mIron, false);
        }
        // glass and mullions
        var glass = Surfaces.Alpha(null, new Color(0.55f, 0.75f, 0.9f, 0.10f));
        for (int j = 0; j < 12; j++)
        {
            float a = j * 30f * Mathf.Deg2Rad;
            Vector3 dir = new Vector3(Mathf.Sin(a), 0f, Mathf.Cos(a));
            Prim(PrimitiveType.Cube, tower, dir * 2.75f + Vector3.up * 25.7f, new Vector3(0.12f, 3.4f, 0.12f), Quaternion.identity, mIron, false);
            float a2 = (j * 30f + 15f) * Mathf.Deg2Rad;
            Vector3 d2 = new Vector3(Mathf.Sin(a2), 0f, Mathf.Cos(a2));
            var pane = Prim(PrimitiveType.Cube, tower, d2 * 2.72f + Vector3.up * 25.7f, new Vector3(1.4f, 3.3f, 0.05f), Quaternion.LookRotation(d2), glass, true);
            pane.GetComponent<Renderer>().shadowCastingMode = ShadowCastingMode.Off;
        }
        Cyl(tower, new Vector3(0f, 27.45f, 0f), 2.9f, 0.18f, mIron);
        MeshObj(tower, MeshKit.Cone(3.2f, 2.4f, 16), new Vector3(0f, 27.55f, 0f), Quaternion.identity, Vector3.one, mRed, false);
        Sph(tower, new Vector3(0f, 30.1f, 0f), 0.22f, mBrass);
        Cyl(tower, new Vector3(0f, 30.7f, 0f), 0.02f, 1.2f, mIron);

        // ---- the lamp
        var ped = Cyl(tower, new Vector3(0f, 24.55f, 0f), 0.8f, 1.1f, mStoneDark, true);
        Tag(ped, "stone");
        Cyl(tower, new Vector3(0f, 25.6f, 0f), 0.62f, 1.7f, Surfaces.Alpha(null, new Color(0.6f, 0.8f, 0.95f, 0.14f)));
        foreach (float by in new[] { 24.95f, 25.6f, 26.3f }) Cyl(tower, new Vector3(0f, by, 0f), 0.66f, 0.07f, mBrass);
        Cyl(tower, new Vector3(0f, 25.6f, 0f), 0.1f, 0.6f, mIron);
        var oilV = Cyl(tower, new Vector3(0f, 25.0f, 0f), 0.3f, 0.28f, Surfaces.Metal(new Color(0.5f, 0.38f, 0.14f), 0.5f)); oilV.SetActive(false);
        var manV = Sph(tower, new Vector3(0f, 25.65f, 0f), 0.11f, Surfaces.Glow(new Color(0.9f, 0.8f, 0.6f))); manV.SetActive(false);
        var crankV = Grp("CrankV", tower); crankV.localPosition = new Vector3(0.75f, 25.2f, 0f);
        Box(crankV, Vector3.zero, new Vector3(0.3f, 0.05f, 0.05f), mIron, false);
        Box(crankV, new Vector3(0.14f, -0.1f, 0f), new Vector3(0.05f, 0.25f, 0.05f), mRust, false);
        crankV.gameObject.SetActive(false);
        var flameV = Sph(tower, new Vector3(0f, 25.65f, 0f), 0.2f, Surfaces.Glow(new Color(7f, 4.2f, 1.4f))); flameV.SetActive(false);
        var lampLight = new GameObject("LampLight").AddComponent<Light>();
        lampLight.transform.SetParent(tower, false); lampLight.transform.localPosition = new Vector3(0f, 25.6f, 0f);
        lampLight.type = LightType.Point; lampLight.range = 30f; lampLight.intensity = 0f; lampLight.color = new Color(1f, 0.78f, 0.45f);
        lampLight.enabled = false;
        var assembly = ped.AddComponent<LampAssembly>();
        assembly.oilVisual = oilV; assembly.mantleVisual = manV; assembly.crankVisual = crankV.gameObject; assembly.flameVisual = flameV;
        assembly.lampLight = lampLight; assembly.towerPos = center;

        // desk with the last page
        float da = 60f * Mathf.Deg2Rad;
        Vector3 dp = new Vector3(Mathf.Sin(da) * 1.9f, 24.0f, Mathf.Cos(da) * 1.9f);
        Prim(PrimitiveType.Cube, tower, dp + Vector3.up * 0.4f, new Vector3(0.5f, 0.8f, 1.1f), Quaternion.LookRotation(new Vector3(Mathf.Sin(da), 0f, Mathf.Cos(da))), mWoodDark, true);
        Vector3 notePos = tower.TransformPoint(dp + Vector3.up * 0.84f);
        MakeNote(tower, "last", notePos, 0f);
        // note inside the door, on a crate
        Prim(PrimitiveType.Cube, tower, new Vector3(1.8f, 0.3f, 2.6f), new Vector3(0.7f, 0.6f, 0.7f), Quaternion.Euler(0f, 20f, 0f), mWoodPale, true);
        MakeNote(tower, "base", tower.TransformPoint(new Vector3(1.8f, 0.64f, 2.6f)), 10f);
        MakeFlask(tower, tower.TransformPoint(new Vector3(-1.7f, 0.1f, 3.0f)));

        // ---- the beam (hidden until the finale)
        var beamRoot = new GameObject("BeamRoot").transform;
        beamRoot.SetParent(tower, false);
        beamRoot.localPosition = new Vector3(0f, 25.6f, 0f);
        var beamMesh = MeshKit.Beam(150f, 0.3f, 11f, 20);
        var bm = Surfaces.Additive(Surfaces.BeamGradient(), new Color(1f, 0.88f, 0.65f, 0.30f));
        var bm2 = Surfaces.Additive(Surfaces.BeamGradient(), new Color(1f, 0.92f, 0.75f, 0.35f));
        Light firstLight = null;
        for (int side = 0; side < 2; side++)
        {
            var arm = new GameObject("Arm" + side).transform;
            arm.SetParent(beamRoot, false);
            arm.localRotation = Quaternion.Euler(0f, side * 180f, 0f);
            var outerCone = MeshObj(arm, beamMesh, Vector3.zero, Quaternion.identity, Vector3.one, bm, false);
            var innerCone = MeshObj(arm, beamMesh, Vector3.zero, Quaternion.identity, new Vector3(0.45f, 0.45f, 1f), bm2, false);
            outerCone.GetComponent<Renderer>().shadowCastingMode = ShadowCastingMode.Off;
            innerCone.GetComponent<Renderer>().shadowCastingMode = ShadowCastingMode.Off;
            var sl = new GameObject("BeamSpot").AddComponent<Light>();
            sl.transform.SetParent(arm, false);
            sl.type = LightType.Spot; sl.range = 140f; sl.spotAngle = 22f; sl.innerSpotAngle = 8f;
            sl.intensity = 14f; sl.color = new Color(1f, 0.92f, 0.78f); sl.shadows = LightShadows.None; sl.enabled = false;
            if (firstLight == null) firstLight = sl;
        }
        beamRoot.gameObject.SetActive(false);
        assembly.beamRoot = beamRoot; assembly.beamLight = firstLight;

        // ---- those who wait in the water
        var figs = Grp("Drowned", Root);
        var list = new List<Drowned>();
        int tries = 0;
        while (list.Count < 44 && tries < 600)
        {
            tries++;
            float ang = Rnd(-100f, 260f) * Mathf.Deg2Rad;
            float rad = Rnd(22f, 62f);
            float fx = center.x + Mathf.Sin(ang) * rad, fz = center.z + Mathf.Cos(ang) * rad;
            if (H(fx, fz) > -0.9f) continue;
            Transform head;
            var f = MakeFigure(figs, out head);
            var dr = f.AddComponent<Drowned>();
            dr.head = head;
            dr.Setup(new Vector3(fx, -1.0f, fz), center);
            list.Add(dr);
        }
        assembly.figures = list.ToArray();

        // ---- figures on the shingle, visible only after the player has climbed high enough to look down
        var shore = Grp("ShoreFigures", Root);
        int placed = 0; tries = 0;
        while (placed < 16 && tries < 800)
        {
            tries++;
            float ang = Rnd(-120f, 250f) * Mathf.Deg2Rad;
            float rad = Rnd(16f, 42f);
            float fx = center.x + Mathf.Sin(ang) * rad, fz = center.z + Mathf.Cos(ang) * rad;
            float h = H(fx, fz);
            if (h < 0.1f || h > 0.7f) continue;
            Transform head;
            var f = MakeFigure(shore, out head);
            f.transform.position = new Vector3(fx, h, fz);
            Vector3 d = center - f.transform.position; d.y = 0f;
            f.transform.rotation = Quaternion.LookRotation(d);
            head.localRotation = Quaternion.Euler(Rnd(0f, 14f), 0f, 0f);
            placed++;
        }
        shore.gameObject.SetActive(false);
        AddZone("towerHigh", center + new Vector3(0f, 17f, 0f), new Vector3(9f, 14f, 9f), 0.15f, () => shore.gameObject.SetActive(true), null, true);
        AddZone("tower", center + new Vector3(0f, 11f, 0f), new Vector3(9f, 24f, 9f), 0.12f);

        // lamp at the foot of the tower and a last flask on the way up
        MakeLampPost(Root, Ground(10.6f, 88.0f), true, Ground(8.0f, 88.6f, 0.05f), 0f);
        MakeFlask(Root, Ground(2.2f, 86.5f, 0.02f));
    }
}
