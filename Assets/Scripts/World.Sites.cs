using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

// The landing, the radio hut, the cliff gate and the crossroads.
public static partial class World
{
    // note pinned to a wall, facing `facing`
    static NoteItem WallNote(Transform p, string id, Vector3 pos, Vector3 facing)
    {
        facing.y = 0f; facing.Normalize();
        float yaw = Mathf.Atan2(-facing.x, -facing.z) * Mathf.Rad2Deg;
        return MakeNote(p, id, pos, yaw, -90f);
    }

    // runs act once the point has been out of the player's sight for a moment
    static IEnumerator WhenUnseen(Vector3 point, float minDelay, System.Action act)
    {
        yield return new WaitForSeconds(minDelay);
        for (int i = 0; i < 600; i++)
        {
            var gm = GameManager.I;
            if (gm == null) yield break;
            if (gm.Playing && !LookCheck.Seen(Camera.main, point, 60f)) { act(); yield break; }
            yield return new WaitForSeconds(0.5f);
        }
    }

    static void Later(Vector3 point, float delay, System.Action act)
    {
        if (GameManager.I != null) GameManager.I.StartCoroutine(WhenUnseen(point, delay, act));
    }

    static Transform MakeBoat(Transform p, Vector3 pos, float yaw, float roll)
    {
        var b = Grp("Boat", p);
        b.position = pos; b.rotation = Quaternion.Euler(0f, yaw, roll);
        Box(b, new Vector3(0f, 0.15f, 0f), new Vector3(1.3f, 0.08f, 3.2f), mWoodDark, false);
        BoxE(b, new Vector3(-0.64f, 0.42f, 0f), new Vector3(0.07f, 0.6f, 3.2f), new Vector3(0f, 0f, -14f), mWoodDark, false);
        BoxE(b, new Vector3(0.64f, 0.42f, 0f), new Vector3(0.07f, 0.6f, 3.2f), new Vector3(0f, 0f, 14f), mWoodDark, false);
        Box(b, new Vector3(0f, 0.4f, -1.6f), new Vector3(1.3f, 0.55f, 0.07f), mWoodDark, false);
        BoxR(b, new Vector3(-0.32f, 0.42f, 2.0f), new Vector3(0.07f, 0.6f, 1.0f), 37.8f, mWoodDark, false);
        BoxR(b, new Vector3(0.32f, 0.42f, 2.0f), new Vector3(0.07f, 0.6f, 1.0f), -37.8f, mWoodDark, false);
        Box(b, new Vector3(0f, 0.4f, 0.3f), new Vector3(1.2f, 0.05f, 0.3f), mWoodMid, false);
        Box(b, new Vector3(0f, 0.4f, -0.9f), new Vector3(1.2f, 0.05f, 0.3f), mWoodMid, false);
        BoxE(b, new Vector3(0.45f, 0.75f, 0.2f), new Vector3(0.05f, 0.05f, 2.0f), new Vector3(0f, 20f, 40f), mWoodPale, false);
        return b;
    }

    // ------------------------------------------------------------------ the landing
    static void BuildDock()
    {
        var g = Grp("Dock", Root);
        var boards = Grp("Boards", g);
        for (float z = -17f; z < -1.4f; z += 0.42f)
        {
            if (z > -15f && z < -3f && Rnd() < 0.06f) continue;
            BoxR(boards, new Vector3(0f, 0.84f + Rnd(-0.012f, 0.012f), z), new Vector3(2.6f, 0.1f, 0.38f), Rnd(-1.5f, 1.5f), mWoodMid, false);
        }
        var deck = Box(g, new Vector3(0f, 0.79f, -9.2f), new Vector3(2.6f, 0.22f, 15.6f), mWoodDark, true);
        deck.GetComponent<Renderer>().enabled = false;
        Tag(deck, "wood");
        StaticBatchingUtility.Combine(boards.gameObject);
        Box(g, new Vector3(-0.95f, 0.6f, -9.2f), new Vector3(0.16f, 0.22f, 15.6f), mWoodDark, false);
        Box(g, new Vector3(0.95f, 0.6f, -9.2f), new Vector3(0.16f, 0.22f, 15.6f), mWoodDark, false);
        for (float z = -16.6f; z < -2f; z += 3.2f)
            for (int s = -1; s <= 1; s += 2)
            {
                Cyl(g, new Vector3(s * 1.4f, 0.3f, z), 0.12f, 3.0f, mWoodDark, false);
                if (Rnd() < 0.5f) BoxE(g, new Vector3(s * 1.4f, 1.55f, z), new Vector3(0.06f, 0.5f, 0.06f), new Vector3(0f, 0f, s * 8f), mRope, false);
            }
        MakeBoat(g, new Vector3(3.9f, -0.28f, -9f), 18f, 4f);

        // crates, barrels and a drying net on the beach
        float yb = H(-3f, -0.8f);
        var crate = Box(g, new Vector3(-3f, yb + 0.4f, -0.8f), new Vector3(0.9f, 0.8f, 0.9f), mWoodMid, true); Tag(crate, "wood");
        Box(g, new Vector3(-3.1f, yb + 1.0f, -0.7f), new Vector3(0.6f, 0.4f, 0.6f), mWoodPale, true);
        MakeFlask(g, new Vector3(-3f, yb + 0.82f, -1.0f));
        Cyl(g, new Vector3(-4.1f, H(-4.1f, -1.4f) + 0.45f, -1.4f), 0.34f, 0.9f, mWoodDark, true);
        Cyl(g, new Vector3(-4.6f, H(-4.6f, -0.2f) + 0.45f, -0.2f), 0.34f, 0.9f, mRust, true);
        BoxE(g, new Vector3(3.0f, H(3f, 0f) + 0.15f, 0.5f), new Vector3(2.2f, 0.05f, 1.4f), new Vector3(0f, 25f, 6f), mRope, false);

        // the lantern post: the first light in the game
        float px = -1.9f, pz = -2.8f, py = H(px, pz);
        Cyl(g, new Vector3(px, py + 1.3f, pz), 0.08f, 2.6f, mWoodDark, true);
        Box(g, new Vector3(px + 0.4f, py + 2.5f, pz), new Vector3(0.85f, 0.07f, 0.07f), mWoodDark, false);
        Box(g, new Vector3(px + 0.8f, py + 2.3f, pz), new Vector3(0.012f, 0.4f, 0.012f), mIron, false);
        Box(g, new Vector3(px, py + 1.55f, pz - 0.1f), new Vector3(0.55f, 0.75f, 0.04f), mWoodPale, false);
        WallNote(g, "notice", new Vector3(px, py + 1.55f, pz - 0.14f), Vector3.back);
        MakePickup(g, "lantern", new Vector3(px + 0.8f, py + 1.85f, pz), 0f);

        AddZone("dock", new Vector3(0f, 2f, -8f), new Vector3(6f, 6f, 18f), 0f);
    }

    // ------------------------------------------------------------------ radio hut
    static void BuildRadioHut()
    {
        var g = Grp("RadioHut", Root);
        float y0 = 1.2f;
        Vector3 sw = new Vector3(-13.5f, y0, 2f), se = new Vector3(-8.5f, y0, 2f), ne = new Vector3(-8.5f, y0, 6f), nw = new Vector3(-13.5f, y0, 6f);
        Wall(g, sw, se, 2.5f, 0.2f, mWoodMid, new Op(1.5f, 3.2f, 0.9f, 1.8f));
        Window(g, sw, se, 1.5f, 3.2f, 0.9f, 1.8f, mWoodDark);
        Wall(g, se, ne, 2.5f, 0.2f, mWoodMid, new Op(1.4f, 2.4f, 0f, 2.1f));
        Wall(g, ne, nw, 2.5f, 0.2f, mWoodMid, new Op(1.6f, 2.8f, 0.9f, 1.8f));
        Window(g, ne, nw, 1.6f, 2.8f, 0.9f, 1.8f, mWoodDark);
        Wall(g, nw, sw, 2.5f, 0.2f, mWoodMid);
        MakeDoor(g, new Vector3(-8.5f, y0, 3.4f), Vector3.forward, 1.0f, 2.1f, mWoodDark, null, "", new Vector3(-11f, y0, 4f));
        var floor = Box(g, new Vector3(-11f, y0 + 0.05f, 4f), new Vector3(5f, 0.1f, 4f), mFloorWood, true); Tag(floor, "wood");
        MeshObj(g, MeshKit.Gable(4.8f, 1.1f, 5.9f), new Vector3(-11f, y0 + 2.5f, 4f), Quaternion.Euler(0f, 90f, 0f), Vector3.one, mRoof, true);

        // furniture
        Box(g, new Vector3(-12.6f, y0 + 0.75f, 4.0f), new Vector3(0.8f, 0.06f, 1.6f), mWoodDark, true);
        foreach (var lz in new[] { 3.3f, 4.7f }) foreach (var lx in new[] { -12.95f, -12.25f })
            Box(g, new Vector3(lx, y0 + 0.4f, lz), new Vector3(0.06f, 0.7f, 0.06f), mWoodDark, false);
        var radio = Box(g, new Vector3(-12.6f, y0 + 0.92f, 3.6f), new Vector3(0.42f, 0.26f, 0.3f), mWoodDark, true);
        Box(g, new Vector3(-12.39f, y0 + 0.95f, 3.6f), new Vector3(0.02f, 0.1f, 0.2f), Surfaces.Glow(new Color(0.9f, 0.45f, 0.1f)), false);
        Cyl(g, new Vector3(-12.45f, y0 + 1.25f, 3.5f), 0.01f, 0.7f, mIron, false);
        var rs = radio.AddComponent<RadioSet>();
        var dl = new GameObject("Dial").AddComponent<Light>();
        dl.transform.SetParent(radio.transform, false); dl.transform.localPosition = new Vector3(2f, 0.2f, 0f);
        dl.type = LightType.Point; dl.range = 2.2f; dl.intensity = 0.5f; dl.color = new Color(1f, 0.55f, 0.2f); dl.enabled = false;
        rs.dial = dl;
        MakeNote(g, "gatelog", new Vector3(-12.6f, y0 + 0.8f, 4.35f), 20f);
        // chair
        Box(g, new Vector3(-11.8f, y0 + 0.45f, 3.4f), new Vector3(0.45f, 0.05f, 0.45f), mWoodMid, false);
        Box(g, new Vector3(-11.8f, y0 + 0.75f, 3.17f), new Vector3(0.45f, 0.5f, 0.05f), mWoodMid, false);
        // cot and blanket
        Box(g, new Vector3(-10.3f, y0 + 0.35f, 5.3f), new Vector3(2.0f, 0.1f, 0.8f), mWoodDark, true);
        Box(g, new Vector3(-10.3f, y0 + 0.48f, 5.3f), new Vector3(1.9f, 0.14f, 0.7f), mBlanket, false);
        // stove and pipe
        Box(g, new Vector3(-9.3f, y0 + 0.5f, 5.2f), new Vector3(0.6f, 1.0f, 0.6f), mIron, true);
        Cyl(g, new Vector3(-9.3f, y0 + 2.0f, 5.2f), 0.07f, 2.0f, mIron, false);
        WallNote(g, "tide", new Vector3(-9.3f, y0 + 1.7f, 5.68f), Vector3.back);
        // shelf with tins and a spare flask
        Box(g, new Vector3(-13.3f, y0 + 1.4f, 5.0f), new Vector3(0.3f, 0.05f, 1.2f), mWoodDark, false);
        for (int i = 0; i < 4; i++) Cyl(g, new Vector3(-13.3f, y0 + 1.5f, 4.55f + i * 0.28f), 0.06f, 0.14f, mRust, false);
        MakeFlask(g, new Vector3(-13.3f, y0 + 1.43f, 5.55f));
        // the gate key hangs on a nail by the door
        Box(g, new Vector3(-8.65f, y0 + 1.7f, 2.85f), new Vector3(0.05f, 0.45f, 0.22f), mWoodDark, false);
        MakePickup(g, "gatekey", new Vector3(-8.67f, y0 + 1.55f, 2.85f), 0f);

        // a signal lamp outside you can light
        MakeLampPost(g, Ground(-7.2f, 7.4f), true, Ground(-6.2f, 6.6f, 0.05f), 270f);
        AddZone("hut", new Vector3(-11f, y0 + 1.5f, 4f), new Vector3(5f, 3f, 4f), 0f);
    }

    // ------------------------------------------------------------------ the cliff gate
    static void BuildGate()
    {
        var g = Grp("Gate", Root);
        float zw = 30f;
        // long stone wall across the whole island so the gate is the only way through
        var wall = Grp("Wall", g);
        foreach (int side in new[] { -1, 1 })
            for (int k = 0; k < 24; k++)
            {
                float x0 = side * (2.6f + 2.2f * k), x1 = x0 + side * 2.3f;
                float h0 = H(x0, zw), h1 = H(x0 + side * 2.2f, zw);
                float bottom = Mathf.Min(h0, h1) - 0.7f, top = Mathf.Max(h0, h1) + 2.2f;
                if (top < 0.2f) continue;
                var b = Box(wall, new Vector3((x0 + x1) * 0.5f, (bottom + top) * 0.5f, zw), new Vector3(2.3f, top - bottom, 0.8f), mStone, true);
                Tag(b, "stone");
            }
        float y0 = H(0f, zw);
        foreach (int s in new[] { -1, 1 })
        {
            Box(g, new Vector3(s * 2.15f, y0 + 1.5f, zw), new Vector3(0.9f, 3.6f, 0.9f), mStone, true);
            Box(g, new Vector3(s * 2.15f, y0 + 3.4f, zw), new Vector3(1.15f, 0.2f, 1.15f), mStoneDark, false);
            Sph(g, new Vector3(s * 2.15f, y0 + 3.7f, zw), 0.2f, mStoneDark);
        }
        var left = GateLeaf(g, new Vector3(-1.65f, y0, zw), Vector3.right, 1.65f, 2.6f);
        var right = GateLeaf(g, new Vector3(1.65f, y0, zw), Vector3.left, 1.65f, 2.6f);
        var door = left.gameObject.AddComponent<Door>();
        door.leafA = left; door.leafB = right; door.signA = -1f; door.signB = 1f;
        door.keyId = "gatekey"; door.lockedText = "CHAINED SHUT"; door.openAngle = 105f;
        var proxy = right.gameObject.AddComponent<InteractProxy>(); proxy.target = door;

        var chain = Grp("Chain", g);
        for (int i = 0; i < 11; i++)
            Box(chain, new Vector3(-1.5f + i * 0.3f, y0 + 1.25f - Mathf.Sin(i / 10f * Mathf.PI) * -0.08f, zw - 0.12f), new Vector3(0.22f, 0.05f, 0.05f), mIron, false).transform.rotation = Quaternion.Euler(0f, 0f, (i % 2) * 90f);
        Box(chain, new Vector3(0f, y0 + 1.1f, zw - 0.14f), new Vector3(0.14f, 0.22f, 0.07f), mBrass, false);
        door.chain = chain.gameObject;
        door.onOpened = () => GameManager.I.OnGateOpened();
        var dc = left.gameObject.AddComponent<DoorCloser>(); dc.door = door; dc.delay = 25f;

        // dead lamps along the lower path (the oil is long gone)
        MakeLampPost(g, Ground(2.6f, 9.5f), false, Vector3.zero, 0f);
        MakeLampPost(g, Ground(-8f, 18.5f), false, Vector3.zero, 0f);
        MakeLampPost(g, Ground(3.4f, 24f), false, Vector3.zero, 0f);
        MakeFlask(g, Ground(-6.6f, 19.2f, 0.02f));
    }

    static Transform GateLeaf(Transform p, Vector3 hinge, Vector3 along, float w, float h)
    {
        var pivot = Grp("GateLeaf", p);
        pivot.position = hinge;
        pivot.rotation = Quaternion.LookRotation(along);
        Box(pivot, new Vector3(0f, 0.12f, w * 0.5f), new Vector3(0.07f, 0.1f, w), mIron, false);
        Box(pivot, new Vector3(0f, h - 0.1f, w * 0.5f), new Vector3(0.07f, 0.1f, w), mIron, false);
        Box(pivot, new Vector3(0f, h * 0.5f, w * 0.5f), new Vector3(0.05f, 0.07f, w), mIron, false);
        int bars = Mathf.RoundToInt(w / 0.2f);
        for (int i = 0; i <= bars; i++)
        {
            float z = Mathf.Max(0.04f, Mathf.Min(w - 0.04f, i * (w / bars)));
            Box(pivot, new Vector3(0f, h * 0.5f, z), new Vector3(0.035f, h, 0.035f), mIron, false);
            Box(pivot, new Vector3(0f, h + 0.07f, z), new Vector3(0.04f, 0.16f, 0.04f), mIron, false).transform.localRotation = Quaternion.Euler(0f, 0f, 45f);
        }
        var bc = pivot.gameObject.AddComponent<BoxCollider>();
        bc.center = new Vector3(0f, h * 0.5f, w * 0.5f); bc.size = new Vector3(0.12f, h, w);
        return pivot;
    }

    // ------------------------------------------------------------------ the crossroads
    static void BuildHub()
    {
        var g = Grp("Hub", Root);
        float y0 = 3.9f;
        // signpost
        float sx = 3.8f, sz = 49.5f;
        Cyl(g, new Vector3(sx, y0 + 1.4f, sz), 0.07f, 2.8f, mWoodDark, true);
        BoxR(g, new Vector3(sx + 0.55f, y0 + 2.25f, sz), new Vector3(1.1f, 0.2f, 0.04f), 0f, mWoodPale, false);
        BoxR(g, new Vector3(sx - 0.55f, y0 + 2.0f, sz), new Vector3(1.1f, 0.2f, 0.04f), 0f, mWoodPale, false);
        BoxR(g, new Vector3(sx, y0 + 2.5f, sz + 0.55f), new Vector3(1.1f, 0.2f, 0.04f), 90f, mWoodPale, false);
        BoxR(g, new Vector3(sx - 0.4f, y0 + 1.7f, sz - 0.4f), new Vector3(1.1f, 0.2f, 0.04f), 45f, mWoodPale, false);
        Box(g, new Vector3(sx + 1.0f, y0 + 2.25f, sz), new Vector3(0.04f, 0.1f, 0.22f), mWoodDark, false);   // cross tick (chapel)
        Box(g, new Vector3(sx + 1.0f, y0 + 2.25f, sz), new Vector3(0.22f, 0.04f, 0.1f), mWoodDark, false);
        WallNote(g, "sign", new Vector3(sx, y0 + 1.2f, sz - 0.1f), Vector3.back);

        // well
        float wx = -4.6f, wz = 56f;
        var ring = Cyl(g, new Vector3(wx, y0 + 0.45f, wz), 1.0f, 0.9f, mStone, true); Tag(ring, "stone");
        Cyl(g, new Vector3(wx, y0 + 0.9f, wz), 0.78f, 0.04f, mBlack, false);
        Box(g, new Vector3(wx - 0.95f, y0 + 1.5f, wz), new Vector3(0.12f, 2.1f, 0.12f), mWoodDark, false);
        Box(g, new Vector3(wx + 0.95f, y0 + 1.5f, wz), new Vector3(0.12f, 2.1f, 0.12f), mWoodDark, false);
        Box(g, new Vector3(wx, y0 + 2.55f, wz), new Vector3(2.2f, 0.12f, 0.12f), mWoodDark, false);
        Cyl(g, new Vector3(wx, y0 + 2.2f, wz), 0.015f, 0.6f, mRope, false);
        Cyl(g, new Vector3(wx, y0 + 1.85f, wz), 0.13f, 0.22f, mWoodMid, false);
        MakeFlask(g, new Vector3(wx - 1.6f, H(wx - 1.6f, wz - 0.6f) + 0.02f, wz - 0.6f));

        // the crossroads lamp
        MakeLampPost(g, Ground(2.4f, 56.4f), true, Ground(1.2f, 54.6f, 0.05f), 0f);

        // a handcart that never reached the chapel
        float cx = 8.5f, cz = 46f, cy = H(cx, cz);
        BoxE(g, new Vector3(cx, cy + 0.55f, cz), new Vector3(1.6f, 0.1f, 0.9f), new Vector3(0f, 20f, 6f), mWoodDark, false);
        BoxE(g, new Vector3(cx, cy + 0.85f, cz + 0.4f), new Vector3(1.5f, 0.4f, 0.06f), new Vector3(0f, 20f, 6f), mWoodDark, false);
        var wheel = Cyl(g, new Vector3(cx + 0.1f, cy + 0.38f, cz - 0.1f), 0.4f, 0.08f, mWoodDark, false);
        wheel.transform.rotation = Quaternion.Euler(0f, 20f, 90f);

        AddZone("hub", new Vector3(0f, y0 + 3f, 53f), new Vector3(18f, 8f, 18f), 0.03f);
    }
}
