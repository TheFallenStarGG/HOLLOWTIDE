using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

public static partial class World
{
    const float TowerTheta0 = 40f;
    const int TowerSteps = 96;

    static GameObject MakeFigure(Transform parent, out Transform head)
    {
        return CineModels.Figure(parent, out head);
    }

    static void LampFloor(Transform tower)
    {
        const float holeFrom = 6f * 18f + TowerTheta0, holeTo = 15.5f * 18f + TowerTheta0;
        Material wood = Grain(mWoodDark);
        var f = NewForge();
        for (int i = 0; i < 48; i++)
        {
            float a0 = TowerTheta0 + i * 7.5f, a1 = a0 + 7.5f, mid = a0 + 3.75f;
            bool hole = Mathf.Repeat(mid - holeFrom, 360f) < holeTo - holeFrom;
            float inner = hole ? 2.6f : 0.45f;
            var sector = Grp("LampFloor", tower);
            var v = new Vector3[8];
            for (int k = 0; k < 8; k++)
            {
                float a = ((k & 1) == 0 ? a0 : a1) * Mathf.Deg2Rad, r = (k & 2) == 0 ? inner : 3.3f, y = (k & 4) == 0 ? 23.7f : 24f;
                v[k] = new Vector3(Mathf.Sin(a) * r, y, Mathf.Cos(a) * r);
            }
            var mesh = new Mesh { name = "Sector" };
            mesh.vertices = v;
            mesh.triangles = new[] { 0, 1, 3, 0, 3, 2, 4, 6, 7, 4, 7, 5, 0, 4, 5, 0, 5, 1, 2, 3, 7, 2, 7, 6, 0, 2, 6, 0, 6, 4, 1, 5, 7, 1, 7, 3 };
            mesh.RecalculateBounds();
            var mc = sector.gameObject.AddComponent<MeshCollider>();
            mc.sharedMesh = mesh; mc.convex = true;
            Tag(sector.gameObject, "wood");
            Quaternion q = Quaternion.Euler(0f, mid, 0f);
            float len = 3.3f - inner;
            f.Box(wood, q * new Vector3(0f, 23.97f, inner + len * 0.5f), new Vector3(2f * Mathf.Sin(3.75f * Mathf.Deg2Rad) * (inner + len * 0.5f) - 0.008f, 0.06f, len), q, 0.008f);
            f.Box(wood, q * new Vector3(0f, 23.84f, inner + 0.08f), new Vector3(2f * Mathf.Sin(3.75f * Mathf.Deg2Rad) * (inner + 0.2f), 0.2f, 0.12f), q, 0.012f);
        }
        for (float a = holeFrom; a < holeTo - 18f; a += 18f)
        {
            Quaternion q = Quaternion.Euler(0f, a, 0f), n = Quaternion.Euler(0f, a + 18f, 0f);
            f.Rod(mIron, q * new Vector3(0f, 24f, 2.6f), q * new Vector3(0f, 24.9f, 2.6f), 0.022f, 0.018f);
            f.Rod(wood, q * new Vector3(0f, 24.9f, 2.6f), n * new Vector3(0f, 24.9f, 2.6f), 0.035f, 0.035f);
        }
        f.Build(tower);
    }

    static Material BeamMaterial(Color colour)
    {
        var packed = Resources.Load<Material>("HollowBeam");
        if (packed == null) return Surfaces.Additive(Surfaces.BeamGradient(), colour);
        var m = new Material(packed.shader);
        m.SetTexture("_BaseMap", Surfaces.BeamGradient());
        m.SetColor("_BaseColor", colour);
        return m;
    }

    static void BuildLighthouse()
    {
        var tower = Grp("Lighthouse", Root);
        float baseY = 11.5f;
        tower.position = new Vector3(6f, baseY, 98f);
        tower.rotation = Quaternion.Euler(0f, 180f, 0f);
        Vector3 center = tower.position;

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
        ArchTower(tower, cuts);
        ArchTowerInside(tower, cuts);

        var bf = Cyl(tower, new Vector3(0f, -0.1f, 0f), 4.4f, 0.3f, mStone, true); Tag(bf, "stone");
        var newel = Cyl(tower, new Vector3(0f, 12.1f, 0f), 0.5f, 24.2f, mStoneDark, true); Tag(newel, "stone");
        Vector3 hingeW = tower.TransformPoint(new Vector3(-0.62f, 0f, 4.75f));
        Vector3 alongW = tower.TransformDirection(Vector3.right);
        var door = MakeDoor(tower, hingeW, alongW, 1.2f, 2.9f, mIron, "towerkey", "LOCKED   -   AN IRON DOOR", center);
        door.openAngle = 110f;
        for (int i = 0; i < 3; i++)
        {
            var st = Box(tower, new Vector3(0f, -0.1f - i * 0.12f + 0.12f, 5.6f + i * 0.5f), new Vector3(2.2f, 0.12f, 0.5f), mStone, true);
            Tag(st, "stone");
        }

        for (int i = 0; i < TowerSteps; i++)
        {
            float a = (TowerTheta0 + 18f * i) * Mathf.Deg2Rad;
            Vector3 dir = new Vector3(Mathf.Sin(a), 0f, Mathf.Cos(a));
            Vector3 c = dir * 1.55f + Vector3.up * (0.25f * (i + 1) - 0.11f);
            var s = Prim(PrimitiveType.Cube, tower, c, new Vector3(0.6f, 0.22f, 1.8f), Quaternion.LookRotation(dir), mWoodMid, true);
            Tag(s, "stone");
            if (i % 4 == 0) Prim(PrimitiveType.Cube, tower, dir * 2.3f + Vector3.up * (0.25f * (i + 1) - 0.5f), new Vector3(0.1f, 0.8f, 0.1f), Quaternion.LookRotation(dir), mIron, false);
        }

        LampFloor(tower);
        for (int k = 0; k < 24; k++)
        {
            float a = k * 15f * Mathf.Deg2Rad;
            Vector3 dir = new Vector3(Mathf.Sin(a), 0f, Mathf.Cos(a));
            Prim(PrimitiveType.Cube, tower, dir * 3.95f + Vector3.up * 23.9f, new Vector3(1.05f, 0.2f, 0.95f), Quaternion.LookRotation(dir), mIron, false);
            if (k % 2 == 0) Prim(PrimitiveType.Cube, tower, dir * 4.3f + Vector3.up * 24.5f, new Vector3(0.05f, 1.0f, 0.05f), Quaternion.identity, mIron, false);
        }
        var glass = Surfaces.Alpha(null, new Color(0.55f, 0.75f, 0.9f, 0.10f));
        Transform galleryDoor = null;
        for (int j = 0; j < 12; j++)
        {
            float a = j * 30f * Mathf.Deg2Rad;
            Vector3 dir = new Vector3(Mathf.Sin(a), 0f, Mathf.Cos(a));
            Prim(PrimitiveType.Cube, tower, dir * 2.75f + Vector3.up * 25.7f, new Vector3(0.12f, 3.4f, 0.12f), Quaternion.identity, mIron, false);
            float a2 = (j * 30f + 15f) * Mathf.Deg2Rad;
            Vector3 d2 = new Vector3(Mathf.Sin(a2), 0f, Mathf.Cos(a2));
            var holder = tower;
            Vector3 panePos = d2 * 2.72f + Vector3.up * 25.7f;
            Quaternion paneRot = Quaternion.LookRotation(d2);
            if (j == 11)
            {
                galleryDoor = Grp("GalleryDoor", tower);
                galleryDoor.localPosition = panePos - paneRot * Vector3.right * 0.66f;
                galleryDoor.localRotation = paneRot;
                holder = galleryDoor;
                panePos = new Vector3(0.66f, 0f, 0f);
                paneRot = Quaternion.identity;
            }
            var pane = Prim(PrimitiveType.Cube, holder, panePos, new Vector3(j == 11 ? 1.28f : 1.4f, 3.3f, 0.05f), paneRot, glass, true);
            pane.GetComponent<Renderer>().shadowCastingMode = ShadowCastingMode.Off;
        }
        var frame = NewForge();
        foreach (float fx in new[] { 0.03f, 1.29f })
            frame.Box(mIron, new Vector3(fx, 0f, 0f), new Vector3(0.06f, 3.3f, 0.08f), Quaternion.identity, 0.012f);
        foreach (float fy in new[] { -1.62f, -0.55f, 1.62f })
            frame.Box(mIron, new Vector3(0.66f, fy, 0f), new Vector3(1.28f, 0.07f, 0.08f), Quaternion.identity, 0.012f);
        frame.Ball(mBrass, new Vector3(1.16f, -0.62f, 0.09f), Vector3.one * 0.045f, 12);
        frame.Ball(mBrass, new Vector3(1.16f, -0.62f, -0.09f), Vector3.one * 0.045f, 12);
        frame.Build(galleryDoor);

        var rail = NewForge();
        rail.Ring(mIron, Vector3.up * 25.06f, Quaternion.identity, 4.3f, 0.045f, 96);
        rail.Ring(mIron, Vector3.up * 24.55f, Quaternion.identity, 4.3f, 0.02f, 96);
        for (int k = 0; k < 72; k++)
        {
            float a = k * 5f * Mathf.Deg2Rad;
            Vector3 dir = new Vector3(Mathf.Sin(a), 0f, Mathf.Cos(a));
            rail.Rod(mIron, dir * 4.3f + Vector3.up * 24f, dir * 4.3f + Vector3.up * 25.04f, 0.016f, 0.014f, 8);
        }
        rail.Build(tower);
        Cyl(tower, new Vector3(0f, 27.45f, 0f), 2.9f, 0.18f, mIron);
        MeshObj(tower, MeshKit.Cone(3.2f, 2.4f, 16), new Vector3(0f, 27.55f, 0f), Quaternion.identity, Vector3.one, mRed, false);
        Sph(tower, new Vector3(0f, 30.1f, 0f), 0.22f, mBrass);
        Cyl(tower, new Vector3(0f, 30.7f, 0f), 0.02f, 1.2f, mIron);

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
        var lensV = Grp("LensV", tower);
        Cyl(lensV, new Vector3(0f, 25.6f, 0f), 0.98f, 0.08f, mBrass);
        Cyl(lensV, new Vector3(0f, 25.6f, 0f), 0.92f, 1.3f, Surfaces.Alpha(null, new Color(0.7f, 0.9f, 1f, 0.16f)));
        Cyl(lensV, new Vector3(0f, 24.95f, 0f), 0.98f, 0.06f, mBrass);
        lensV.gameObject.SetActive(false);
        var weightV = Grp("WeightV", tower); weightV.localPosition = new Vector3(-1.15f, 25.0f, 0f);
        Box(weightV, Vector3.zero, new Vector3(0.3f, 0.42f, 0.3f), mIron, false);
        Cyl(weightV, new Vector3(0f, 1.3f, 0f), 0.012f, 2.2f, mIron);
        weightV.gameObject.SetActive(false);
        var flameV = CineModels.FlameObject(tower, new Vector3(0f, 25.7f, 0f), new Vector3(0.24f, 0.46f, 0.24f), Surfaces.Glow(new Color(7f, 4.2f, 1.4f))); flameV.AddComponent<CineFlame>(); flameV.SetActive(false);
        var lampLight = new GameObject("LampLight").AddComponent<Light>();
        lampLight.transform.SetParent(tower, false); lampLight.transform.localPosition = new Vector3(0f, 25.6f, 0f);
        lampLight.type = LightType.Point; lampLight.range = 45f; lampLight.intensity = 0f; lampLight.color = new Color(1f, 0.78f, 0.45f);
        lampLight.enabled = false;
        var assembly = ped.AddComponent<LampAssembly>();
        assembly.visuals = new[] { oilV, manV, crankV.gameObject, lensV.gameObject, weightV.gameObject };
        assembly.flameVisual = flameV;
        assembly.lampLight = lampLight; assembly.towerPos = center;
        assembly.galleryDoor = galleryDoor;

        float da = 60f * Mathf.Deg2Rad;
        Vector3 dp = new Vector3(Mathf.Sin(da) * 1.9f, 24.0f, Mathf.Cos(da) * 1.9f);
        Prim(PrimitiveType.Cube, tower, dp + Vector3.up * 0.4f, new Vector3(0.5f, 0.8f, 1.1f), Quaternion.LookRotation(new Vector3(Mathf.Sin(da), 0f, Mathf.Cos(da))), mWoodDark, true);
        Vector3 notePos = tower.TransformPoint(dp + Vector3.up * 0.84f);
        MakeNote(tower, "last", notePos, 0f);
        Prim(PrimitiveType.Cube, tower, new Vector3(1.8f, 0.3f, 2.6f), new Vector3(0.7f, 0.6f, 0.7f), Quaternion.Euler(0f, 20f, 0f), mWoodPale, true);
        MakeNote(tower, "base", tower.TransformPoint(new Vector3(1.8f, 0.64f, 2.6f)), 10f);
        MakeFlask(tower, tower.TransformPoint(new Vector3(-1.7f, 0.1f, 3.0f)));

        var beamRoot = new GameObject("BeamRoot").transform;
        beamRoot.SetParent(tower, false);
        beamRoot.localPosition = new Vector3(0f, 25.6f, 0f);
        var beamMesh = MeshKit.Beam(150f, 0.3f, 11f, 48);
        var bm = BeamMaterial(new Color(1f, 0.88f, 0.65f, 0.30f));
        var bm2 = BeamMaterial(new Color(1f, 0.92f, 0.75f, 0.35f));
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

        var figs = Grp("Drowned", Root);
        var list = new List<Drowned>();
        int tries = 0;
        while (list.Count < 110 && tries < 9000)
        {
            tries++;
            float fx = Rnd(-170f, 170f), fz = Rnd(-30f, 250f);
            float dx = fx - center.x, dz = fz - center.z;
            float dist = Mathf.Sqrt(dx * dx + dz * dz);
            if (dist < 35f || dist > 150f) continue;
            float h = H(fx, fz);
            if (h > -0.95f || h < -2.3f) continue;
            Transform head;
            var f = MakeFigure(figs, out head);
            var dr = f.AddComponent<Drowned>();
            dr.head = head;
            var gl = Glint(f.transform, new Vector3(0.36f, 1.1f, 0.28f), new Color(1f, 0.7f, 0.35f, 0.6f), 0.5f);
            gl.SetActive(false);
            dr.glint = gl;
            dr.Setup(new Vector3(fx, -1.0f, fz), center);
            list.Add(dr);
        }
        assembly.figures = list.ToArray();

        AddZone("towerHigh", center + new Vector3(0f, 17f, 0f), new Vector3(9f, 14f, 9f), 0.15f, Thought("From up here the whole island is listening."), null, true);
        AddZone("tower", center + new Vector3(0f, 11f, 0f), new Vector3(9f, 24f, 9f), 0.12f, Thought("The stairs go up and up. Something above you is climbing too."), null, true);

        MakeLampPost(Root, Ground(10.6f, 88.0f), true, Ground(8.0f, 88.6f, 0.05f), 0f);
        MakeFlask(Root, Ground(2.2f, 86.5f, 0.02f));
    }
}
