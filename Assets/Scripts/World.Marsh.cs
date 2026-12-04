using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

public static partial class World
{
    static void Boardwalk(Transform g, Transform vis, Vector3 a, Vector3 b, float width, float y)
    {
        Vector3 d = b - a; d.y = 0f;
        float len = d.magnitude;
        if (len < 0.1f) return;
        d /= len;
        float yaw = Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg;
        Quaternion rot = Quaternion.Euler(0f, yaw, 0f);
        Vector3 mid = (a + b) * 0.5f; mid.y = y;
        var deck = Prim(PrimitiveType.Cube, g, mid + Vector3.down * 0.05f, new Vector3(width, 0.2f, len), rot, mWoodDark, true);
        deck.GetComponent<Renderer>().enabled = false;
        Tag(deck, "wood");
        int n = Mathf.Max(1, Mathf.RoundToInt(len / 0.45f));
        for (int i = 0; i < n; i++)
        {
            Vector3 pp = a + d * ((i + 0.5f) * len / n); pp.y = y;
            Prim(PrimitiveType.Cube, vis, pp, new Vector3(width, 0.08f, len / n - 0.03f), Quaternion.Euler(0f, yaw + Rnd(-1.5f, 1.5f), 0f), (i % 3 == 0) ? mWoodPale : mWoodMid, false);
        }
        Vector3 right = new Vector3(d.z, 0f, -d.x);
        for (float s = 0f; s <= len; s += 3f)
            for (int side = -1; side <= 1; side += 2)
            {
                Vector3 pp = a + d * s + right * (side * (width * 0.5f + 0.05f)); pp.y = y - 0.95f;
                Cyl(vis, pp, 0.07f, 2.2f, mWoodDark);
            }
        walkSegs.Add(new Vector4(a.x, a.z, b.x, b.z));
    }

    static bool NearWalk(float x, float z, float m)
    {
        for (int i = 0; i < walkSegs.Count; i++)
        {
            Vector4 s = walkSegs[i];
            Vector2 a = new Vector2(s.x, s.y), b = new Vector2(s.z, s.w), q = new Vector2(x, z);
            Vector2 ab = b - a;
            float t = Mathf.Clamp01(Vector2.Dot(q - a, ab) / Mathf.Max(0.0001f, ab.sqrMagnitude));
            if ((q - (a + ab * t)).sqrMagnitude < m * m) return true;
        }
        return false;
    }

    static Transform HangLamp(Transform g, Vector3 top, float cord)
    {
        var piv = Grp("HangLamp", g);
        piv.position = top;
        Cyl(piv, new Vector3(0f, -cord * 0.5f, 0f), 0.008f, cord, mRope);
        Box(piv, new Vector3(0f, -cord - 0.12f, 0f), new Vector3(0.16f, 0.24f, 0.16f), mDeadGlass, false);
        Box(piv, new Vector3(0f, -cord, 0f), new Vector3(0.18f, 0.03f, 0.18f), mIron, false);
        piv.gameObject.AddComponent<Swinger>();
        return piv;
    }

    static BeaconPost MakeBeacon(Transform g, Vector3 pos, BeaconPuzzle puzzle)
    {
        float y = 1.1f;
        var deck = Box(g, new Vector3(pos.x, y - 0.05f, pos.z), new Vector3(3f, 0.2f, 3f), mWoodMid, true);
        Tag(deck, "wood");
        foreach (float sx in new[] { -1.3f, 1.3f }) foreach (float sz in new[] { -1.3f, 1.3f })
            Cyl(g, new Vector3(pos.x + sx, y - 0.95f, pos.z + sz), 0.08f, 2.2f, mWoodDark);
        var post = Grp("Beacon", g);
        post.position = new Vector3(pos.x, y, pos.z);
        Cyl(post, new Vector3(0f, 0.9f, 0f), 0.08f, 1.8f, mWoodDark);
        Cyl(post, new Vector3(0f, 1.85f, 0f), 0.34f, 0.12f, mIron);
        var flame = Sph(post, new Vector3(0f, 2.0f, 0f), 0.1f, Surfaces.Glow(new Color(4f, 2.2f, 0.6f)));
        flame.transform.localScale = new Vector3(0.18f, 0.32f, 0.18f);
        var halo = Glint(post, new Vector3(0f, 2.05f, 0f), new Color(1f, 0.6f, 0.25f, 0.55f), 3f);
        var lg = new GameObject("Light").AddComponent<Light>();
        lg.transform.SetParent(post, false); lg.transform.localPosition = new Vector3(0f, 2.1f, 0f);
        lg.type = LightType.Point; lg.range = 13f; lg.intensity = 2.8f; lg.color = new Color(1f, 0.62f, 0.3f); lg.shadows = LightShadows.None;
        var fl = lg.gameObject.AddComponent<Flicker>(); fl.target = lg; fl.baseIntensity = 2.8f; fl.amount = 0.25f;
        flame.SetActive(false); halo.SetActive(false); lg.enabled = false;
        var bp = post.gameObject.AddComponent<BeaconPost>();
        bp.puzzle = puzzle; bp.lampLight = lg; bp.flame = flame; bp.halo = halo;
        var bc = post.gameObject.AddComponent<BoxCollider>();
        bc.size = new Vector3(0.9f, 2.4f, 0.9f); bc.center = new Vector3(0f, 1.2f, 0f);
        return bp;
    }

    static void BuildBoathouseBarricade()
    {
        var g = Grp("Barricade", Root);
        float y0 = 1.05f;
        var root = new GameObject("BoatBarricade");
        root.transform.SetParent(g, false);
        root.transform.position = new Vector3(-33.2f, y0 + 1.2f, 22f);
        var bc = root.AddComponent<BoxCollider>();
        bc.size = new Vector3(0.5f, 2.4f, 1.7f);
        var bar = root.AddComponent<Barricade>();
        var planks = new List<GameObject>();
        for (int i = 0; i < 5; i++)
            planks.Add(BoxE(root.transform, new Vector3(0f, -0.9f + i * 0.45f, 0f), new Vector3(0.08f, 0.2f, 1.75f), new Vector3(Rnd(-9f, 9f), 0f, 0f), mWoodPale, false));
        planks.Add(BoxE(root.transform, new Vector3(0.07f, 0f, -0.4f), new Vector3(0.07f, 2.3f, 0.16f), new Vector3(0f, 0f, 4f), mWoodMid, false));
        planks.Add(BoxE(root.transform, new Vector3(0.07f, 0f, 0.4f), new Vector3(0.07f, 2.3f, 0.16f), new Vector3(0f, 0f, -4f), mWoodMid, false));
        bar.planks = planks.ToArray();
        WallNote(g, "boarded", new Vector3(-33.25f, y0 + 1.3f, 20.2f), Vector3.right);
    }

    static void BuildMarsh()
    {
        var g = Grp("Marsh", Root);
        var vis = Grp("Vis", g);
        float wy = 1.1f;
        Boardwalk(g, vis, new Vector3(-80f, 0f, 70f), new Vector3(-94f, 0f, 70f), 1.8f, wy);
        Boardwalk(g, vis, new Vector3(-94f, 0f, 70f), new Vector3(-94f, 0f, 56f), 1.8f, wy);
        Boardwalk(g, vis, new Vector3(-94f, 0f, 56f), new Vector3(-82f, 0f, 56f), 1.8f, wy);
        Boardwalk(g, vis, new Vector3(-94f, 0f, 56f), new Vector3(-106f, 0f, 56f), 1.8f, wy);
        Boardwalk(g, vis, new Vector3(-90f, 0f, 70f), new Vector3(-90f, 0f, 106f), 1.8f, wy);
        Boardwalk(g, vis, new Vector3(-90f, 0f, 106f), new Vector3(-78f, 0f, 106f), 1.8f, wy);
        Boardwalk(g, vis, new Vector3(-90f, 0f, 106f), new Vector3(-90f, 0f, 118f), 1.8f, wy);
        Boardwalk(g, vis, new Vector3(-94f, 0f, 70f), new Vector3(-100f, 0f, 70f), 1.8f, wy);
        Boardwalk(g, vis, new Vector3(-106f, 0f, 71f), new Vector3(-116f, 0f, 71f), 1.8f, wy);

        var pz = new GameObject("BeaconPuzzle"); pz.transform.SetParent(g, false);
        var puzzle = pz.AddComponent<BeaconPuzzle>();
        puzzle.total = 5;
        MakeBeacon(g, new Vector3(-82f, 0f, 56f), puzzle);
        MakeBeacon(g, new Vector3(-106f, 0f, 56f), puzzle);
        MakeBeacon(g, new Vector3(-78f, 0f, 106f), puzzle);
        MakeBeacon(g, new Vector3(-90f, 0f, 118f), puzzle);
        MakeBeacon(g, new Vector3(-116f, 0f, 71f), puzzle);

        var cw = Grp("Causeway", g);
        Vector3 ca = new Vector3(-91f, 0f, 84.7f), cb = new Vector3(-105.7f, 0f, 91.8f);
        Vector3 cd = cb - ca; float clen = cd.magnitude; cd /= clen;
        float cyaw = Mathf.Atan2(cd.x, cd.z) * Mathf.Rad2Deg;
        int cn = Mathf.RoundToInt(clen / 0.5f);
        var boards = new Transform[cn];
        for (int i = 0; i < cn; i++)
        {
            Vector3 pp = ca + cd * ((i + 0.5f) * clen / cn); pp.y = -1.4f;
            var bgo = Prim(PrimitiveType.Cube, cw, pp, new Vector3(1.8f, 0.1f, clen / cn - 0.03f), Quaternion.Euler(0f, cyaw, 0f), mWoodMid, true);
            bgo.GetComponent<Collider>().enabled = false;
            Tag(bgo, "wood");
            boards[i] = bgo.transform;
        }
        var rp = cw.gameObject.AddComponent<RisingPath>();
        rp.boards = boards; rp.riseTo = 1.08f;
        puzzle.path = rp;

        WallNote(g, "beacons", new Vector3(-81.6f, wy + 1.5f, 68.6f), Vector3.right);
        Cyl(g, new Vector3(-81.6f, wy + 0.9f, 68.6f), 0.06f, 1.8f, mWoodDark);
        Box(g, new Vector3(-81.62f, wy + 1.5f, 68.6f), new Vector3(0.04f, 0.5f, 0.6f), mWoodPale, false);

        float y0 = 0.95f;
        Vector3 sw = new Vector3(-106f, y0, 68f), se = new Vector3(-100f, y0, 68f), ne = new Vector3(-100f, y0, 74f), nw = new Vector3(-106f, y0, 74f);
        Wall(g, sw, se, 2.4f, 0.2f, mWoodMid, new Op(2f, 3.2f, 1.0f, 1.9f));
        Window(g, sw, se, 2f, 3.2f, 1.0f, 1.9f, mWoodDark);
        Wall(g, se, ne, 2.4f, 0.2f, mWoodMid, new Op(1.5f, 2.5f, 0f, 2.1f));
        Wall(g, ne, nw, 2.4f, 0.2f, mWoodMid, new Op(2f, 3.2f, 1.0f, 1.9f));
        Window(g, ne, nw, 2f, 3.2f, 1.0f, 1.9f, mWoodDark);
        Wall(g, nw, sw, 2.4f, 0.2f, mWoodMid, new Op(2.5f, 3.5f, 0f, 2.1f));
        MakeDoor(g, new Vector3(-100f, y0, 69.5f), Vector3.forward, 1.0f, 2.1f, mWoodDark, null, "", new Vector3(-103f, y0, 70f));
        MakeDoor(g, new Vector3(-106f, y0, 71.5f), Vector3.back, 1.0f, 2.1f, mWoodDark, null, "", new Vector3(-103f, y0, 71f));
        var floor = Box(g, new Vector3(-103f, y0 + 0.05f, 71f), new Vector3(6f, 0.1f, 6f), mFloorWood, true); Tag(floor, "wood");
        MeshObj(g, MeshKit.Gable(6.8f, 1.2f, 6.9f), new Vector3(-103f, y0 + 2.4f, 71f), Quaternion.Euler(0f, 90f, 0f), Vector3.one, mRoof, true);
        Box(g, new Vector3(-103f, y0 + 0.75f, 72.5f), new Vector3(1.6f, 0.06f, 0.8f), mWoodMid, true);
        foreach (var lx in new[] { -103.7f, -102.3f }) foreach (var lz in new[] { 72.2f, 72.8f })
            Box(g, new Vector3(lx, y0 + 0.4f, lz), new Vector3(0.06f, 0.7f, 0.06f), mWoodDark, false);
        MakeNote(g, "marsh", new Vector3(-103.2f, y0 + 0.8f, 72.5f), 25f);
        Box(g, new Vector3(-104.6f, y0 + 0.3f, 73.1f), new Vector3(1.8f, 0.3f, 1.2f), mWoodDark, true);
        Box(g, new Vector3(-104.6f, y0 + 0.5f, 73.1f), new Vector3(1.7f, 0.12f, 1.1f), mBlanket, false);
        Box(g, new Vector3(-100.9f, y0 + 0.5f, 73.3f), new Vector3(0.6f, 1.0f, 0.6f), mIron, true);
        Cyl(g, new Vector3(-100.9f, y0 + 1.9f, 73.3f), 0.07f, 1.8f, mIron);
        BoxE(g, new Vector3(-105.85f, y0 + 1.6f, 69.2f), new Vector3(0.04f, 1.3f, 1.6f), new Vector3(0f, 0f, 3f), mRope, false);
        HangLamp(g, new Vector3(-103f, y0 + 2.4f, 71f), 0.5f);
        MakeFlask(g, new Vector3(-100.7f, y0 + 0.12f, 69.0f));
        AddZone("shack", new Vector3(-103f, y0 + 1.5f, 71f), new Vector3(6f, 3f, 6f), 0.3f, Thought("Everything in here has been kept dry. Somebody still lives like this."), null, true);

        var wg = Grp("Wreck", g);
        var wv = Grp("Vis", wg);
        float dy = 1.2f;
        var deck2 = Box(wg, new Vector3(-114f, dy - 0.05f, 96f), new Vector3(10.6f, 0.2f, 3.1f), mWoodDark, true); Tag(deck2, "wood");
        Box(wg, new Vector3(-116.5f, dy + 0.7f, 97.6f), new Vector3(6f, 1.4f, 0.18f), mWoodDark, true);
        Box(wg, new Vector3(-110f, dy + 0.7f, 97.6f), new Vector3(3.2f, 1.4f, 0.18f), mWoodDark, true);
        Box(wg, new Vector3(-116.5f, dy + 0.7f, 94.4f), new Vector3(6f, 1.4f, 0.18f), mWoodDark, true);
        Box(wg, new Vector3(-110f, dy + 0.7f, 94.4f), new Vector3(3.2f, 1.4f, 0.18f), mWoodDark, true);
        BoxR(wg, new Vector3(-108.1f, dy + 0.7f, 94.9f), new Vector3(0.18f, 1.4f, 1.9f), -35f, mWoodDark, true);
        BoxR(wg, new Vector3(-108.1f, dy + 0.7f, 97.1f), new Vector3(0.18f, 1.4f, 1.9f), 35f, mWoodDark, true);
        Box(wg, new Vector3(-118f, dy + 1.8f, 94.4f), new Vector3(3.0f, 0.8f, 0.18f), mWoodDark, false);
        Box(wg, new Vector3(-118f, dy + 1.8f, 97.6f), new Vector3(3.0f, 0.8f, 0.18f), mWoodDark, false);
        Box(wg, new Vector3(-116.6f, dy + 1.1f, 94.85f), new Vector3(0.18f, 2.2f, 1.1f), mWoodDark, true);
        Box(wg, new Vector3(-116.6f, dy + 1.1f, 97.15f), new Vector3(0.18f, 2.2f, 1.1f), mWoodDark, true);
        Box(wg, new Vector3(-119.45f, dy + 1.1f, 96f), new Vector3(0.18f, 2.2f, 3.4f), mWoodDark, true);
        Box(wg, new Vector3(-118f, dy + 2.25f, 96f), new Vector3(3.4f, 0.15f, 3.6f), mWoodDark, true);
        Box(wg, new Vector3(-118.6f, dy + 0.5f, 95.6f), new Vector3(0.4f, 0.06f, 1.4f), mWoodMid, true);
        MakePickup(wg, "crowbar", new Vector3(-118.9f, dy + 0.6f, 95.6f), 90f);
        Box(wg, new Vector3(-117.7f, dy + 0.75f, 97.0f), new Vector3(1.0f, 0.06f, 0.7f), mWoodMid, true);
        Box(wg, new Vector3(-117.7f, dy + 0.38f, 97.0f), new Vector3(0.9f, 0.7f, 0.6f), mWoodDark, false);
        MakeNote(wg, "wreckcap", new Vector3(-117.7f, dy + 0.8f, 97.0f), -20f);
        Box(wg, new Vector3(-118.4f, dy + 0.25f, 94.9f), new Vector3(1.6f, 0.3f, 0.9f), mWoodDark, true);
        Box(wg, new Vector3(-118.4f, dy + 0.45f, 94.9f), new Vector3(1.5f, 0.1f, 0.8f), mBlanket, false);
        MakeFlask(wg, new Vector3(-117.2f, dy + 0.1f, 95.0f));
        Stick(wv, new Vector3(-112f, dy, 96f), new Vector3(-110.6f, dy + 5.6f, 96.5f), 0.12f, mWoodPale);
        Stick(wv, new Vector3(-111.2f, dy + 3.4f, 96.3f), new Vector3(-108.8f, dy + 3.0f, 98.4f), 0.05f, mRope);
        for (int i = 0; i < 6; i++)
            BoxE(wv, new Vector3(-113f + i * 0.7f, 0.9f, 93.2f), new Vector3(0.1f, 1.6f, 0.1f), new Vector3(Rnd(-12f, 12f), 0f, Rnd(-20f, 20f)), mWoodDark, false);

        var glints = new GameObject[40];
        for (int i = 0; i < 20; i++)
        {
            float lx = -116.2f + i * 0.4f;
            foreach (int side in new[] { 0, 1 })
            {
                float lz = side == 0 ? 94.4f : 97.6f;
                Box(wv, new Vector3(lx, dy + 1.55f, lz), new Vector3(0.12f, 0.2f, 0.12f), mDeadGlass, false);
                var gl = Glint(wg, new Vector3(lx, dy + 1.6f, lz), new Color(1f, 0.65f, 0.3f, 0.55f), 0.7f);
                gl.SetActive(false);
                glints[i * 2 + side] = gl;
            }
        }
        var ship = wg.gameObject.AddComponent<ShipLanterns>();
        ship.glints = glints;
        AddZone("wreck", new Vector3(-114f, 2.5f, 96f), new Vector3(12f, 5f, 5f), 0.35f, ship.Kindle, ship.Douse, false);

        var reeds = new List<Vector3>[4];
        for (int i = 0; i < 4; i++) reeds[i] = new List<Vector3>();
        int tries = 0, placed = 0;
        while (placed < 1000 && tries < 7000)
        {
            tries++;
            float x = Rnd(-142f, -46f), z = Rnd(38f, 132f);
            if (MarshAt(x, z) < 0.25f) continue;
            float h = H(x, z);
            if (h < -0.15f || h > 1.3f) continue;
            if (NearWalk(x, z, 1.7f) || !OpenGround(x, z, 1f)) continue;
            reeds[(x > -96f ? 1 : 0) + (z > 80f ? 2 : 0)].Add(new Vector3(x, h - 0.03f, z));
            placed++;
        }
        var reedMat = Surfaces.Grass(Color.white);
        for (int i = 0; i < 4; i++)
        {
            if (reeds[i].Count == 0) continue;
            var rm = MeshKit.Tufts(reeds[i], new Color(0.05f, 0.07f, 0.04f), new Color(0.22f, 0.26f, 0.12f), 777 + i, 0.9f, 1.8f);
            NoShadow(MeshObj(g, rm, Vector3.zero, Quaternion.identity, Vector3.one, reedMat, false));
        }

        var stakes = Grp("Stakes", g);
        for (int i = 0; i < 26; i++)
        {
            float x = Rnd(-130f, -52f), z = Rnd(44f, 124f);
            if (MarshAt(x, z) < 0.3f || NearWalk(x, z, 1.5f) || !OpenGround(x, z, 1f)) continue;
            float h = H(x, z);
            if (h < -0.2f) continue;
            Vector3 p0 = new Vector3(x, h - 0.1f, z);
            Vector3 p1 = p0 + new Vector3(Rnd(-0.4f, 0.4f), Rnd(1.6f, 2.8f), Rnd(-0.4f, 0.4f));
            Stick(stakes, p0, p1, 0.05f, mWoodDark);
            if (Rnd() < 0.4f) HangLamp(stakes, p1, Rnd(0.3f, 0.7f));
        }
        Wicker(g, Ground(-98f, 60f), 20f, 1f);
        Wicker(g, Ground(-84f, 96f), 250f, 1.05f);
        Wicker(g, Ground(-98f, 112f), 140f, 0.95f);

        MakeLampPost(g, Ground(-77f, 67f), true, Ground(-76f, 69f, 0.05f), 270f);
        MakeFlask(g, new Vector3(-82f, wy + 0.1f, 56.6f));
        MakeFlask(g, new Vector3(-90f, wy + 0.1f, 117.4f));

        StaticBatchingUtility.Combine(vis.gameObject);
        StaticBatchingUtility.Combine(wv.gameObject);
        AddZone("marsh", new Vector3(-96f, 2f, 78f), new Vector3(64f, 6f, 76f), 0.18f, Thought("The ground gives a little under every step."), null, true);
    }
}
