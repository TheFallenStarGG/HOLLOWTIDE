using System.Collections;
using System.Collections.Generic;
using UnityEngine;

// The three buildings with puzzles in them: the chapel (candles, bell tower), the keeper's cottage, the boathouse.
public static partial class World
{
    static IEnumerator KnockSeq(Vector3 p, int n, float gap)
    {
        for (int i = 0; i < n; i++)
        {
            AudioDirector.Play("knock", p, 0.8f, 0.9f, 35f);
            yield return new WaitForSeconds(gap);
        }
    }

    // ------------------------------------------------------------------ chapel
    static CandleStand MakeCandleStand(Transform g, Vector3 pos, int index, CandlePuzzle puzzle)
    {
        Cyl(g, pos + new Vector3(0f, 0.03f, 0f), 0.18f, 0.06f, mIron);
        Cyl(g, pos + new Vector3(0f, 0.5f, 0f), 0.03f, 0.9f, mIron);
        Cyl(g, pos + new Vector3(0f, 0.96f, 0f), 0.1f, 0.03f, mBrass);
        Cyl(g, pos + new Vector3(0f, 1.06f, 0f), 0.028f, 0.16f, mBone);
        var flame = Sph(g, pos + new Vector3(0f, 1.2f, 0f), 0.04f, Surfaces.Glow(new Color(4f, 2.2f, 0.6f)));
        flame.transform.localScale = new Vector3(0.05f, 0.1f, 0.05f);
        var lg = new GameObject("CandleLight").AddComponent<Light>();
        lg.transform.SetParent(g, false); lg.transform.position = pos + new Vector3(0f, 1.25f, 0f);
        lg.type = LightType.Point; lg.range = 5.5f; lg.intensity = 1.2f; lg.color = new Color(1f, 0.66f, 0.34f); lg.shadows = LightShadows.None;
        var fl = lg.gameObject.AddComponent<Flicker>(); fl.target = lg; fl.baseIntensity = 1.2f; fl.amount = 0.35f; fl.speed = 9f;
        var hit = new GameObject("CandleStand");
        hit.transform.SetParent(g, false); hit.transform.position = pos + new Vector3(0f, 0.7f, 0f);
        var bc = hit.AddComponent<BoxCollider>(); bc.size = new Vector3(0.5f, 1.5f, 0.5f);
        var cs = hit.AddComponent<CandleStand>();
        cs.index = index; cs.puzzle = puzzle; cs.candleLight = lg; cs.flame = flame;
        flame.SetActive(false); lg.enabled = false;
        return cs;
    }

    // something each of the four dead left behind
    static void MakeRelic(Transform g, int who, Vector3 pos)
    {
        if (who == 0)
        {
            var w = Grp("Wheel", g); w.position = pos + new Vector3(0f, 0.2f, 0f); w.rotation = Quaternion.Euler(70f, 0f, 0f);
            Cyl(w, Vector3.zero, 0.2f, 0.03f, mWoodDark);
            Box(w, Vector3.zero, new Vector3(0.44f, 0.04f, 0.03f), mWoodDark, false);
            Box(w, Vector3.zero, new Vector3(0.03f, 0.04f, 0.44f), mWoodDark, false);
            Cyl(w, Vector3.zero, 0.05f, 0.05f, mBrass);
        }
        else if (who == 1)
        {
            BoxE(g, pos + new Vector3(0f, 0.03f, 0f), new Vector3(0.5f, 0.05f, 0.4f), new Vector3(0f, 20f, 0f), mShroud, false);
            BoxE(g, pos + new Vector3(0.03f, 0.07f, 0.02f), new Vector3(0.4f, 0.05f, 0.3f), new Vector3(0f, -30f, 0f), mShroud, false);
        }
        else if (who == 2)
        {
            Cyl(g, pos + new Vector3(0f, 0.12f, 0f), 0.05f, 0.22f, mBlanket);
            Sph(g, pos + new Vector3(0f, 0.28f, 0f), 0.06f, mBone);
            BoxE(g, pos + new Vector3(0f, 0.18f, 0f), new Vector3(0.2f, 0.03f, 0.03f), new Vector3(0f, 0f, 15f), mBlanket, false);
        }
        else
        {
            var c = Cyl(g, pos + new Vector3(0f, 0.02f, 0f), 0.09f, 0.03f, mRust);
            Box(g, pos + new Vector3(0.1f, 0.03f, 0f), new Vector3(0.04f, 0.015f, 0.05f), mBrass, false);
            BoxE(g, pos + new Vector3(-0.2f, 0.01f, 0.1f), new Vector3(0.3f, 0.015f, 0.03f), new Vector3(0f, 25f, 0f), mRope, false);
        }
    }

    static void BuildChapel()
    {
        var g = Grp("Chapel", Root);
        float y0 = 4.2f, wh = 4.0f, th = 0.35f;
        Vector3 sw = new Vector3(26f, y0, 53.5f), se = new Vector3(37f, y0, 53.5f), ne = new Vector3(37f, y0, 60.5f), nw = new Vector3(26f, y0, 60.5f);
        var stainedA = Surfaces.Glow(new Color(0.06f, 0.05f, 0.18f));
        var stainedB = Surfaces.Glow(new Color(0.16f, 0.04f, 0.05f));
        Op[] win = { new Op(2.2f, 3.2f, 1.0f, 2.8f), new Op(4.7f, 5.7f, 1.0f, 2.8f), new Op(7.2f, 8.2f, 1.0f, 2.8f) };
        Wall(g, sw, se, wh, th, mStone, win);
        Wall(g, ne, nw, wh, th, mStone, win);
        for (int i = 0; i < 3; i++)
        {
            Window(g, sw, se, win[i].a, win[i].b, win[i].y0, win[i].y1, mStoneDark, i == 1 ? stainedB : stainedA);
            Window(g, ne, nw, win[i].a, win[i].b, win[i].y0, win[i].y1, mStoneDark, i == 1 ? stainedB : stainedA);
        }
        Wall(g, se, ne, wh, th, mStone, new Op(2.5f, 4.5f, 0f, 2.4f));
        Wall(g, nw, sw, wh, th, mStone, new Op(2.9f, 4.1f, 0f, 2.5f));
        MakeDoor(g, new Vector3(26f, y0, 57.6f), Vector3.back, 1.2f, 2.5f, mWoodDark, null, "", new Vector3(30f, y0, 57f));
        var floor = Box(g, new Vector3(31.5f, y0 + 0.05f, 57f), new Vector3(11f, 0.1f, 7f), mStoneDark, true); Tag(floor, "stone");
        MeshObj(g, MeshKit.Gable(8.2f, 2.8f, 12.2f), new Vector3(31.5f, y0 + wh, 57f), Quaternion.Euler(0f, 90f, 0f), Vector3.one, mRoof, true);

        // pews
        for (int r = 0; r < 4; r++)
            foreach (float z in new[] { 55.25f, 59.1f })
            {
                float x = 28.5f + r * 1.4f;
                var seat = Box(g, new Vector3(x, y0 + 0.45f, z), new Vector3(0.5f, 0.06f, 2.1f), mWoodMid, true); Tag(seat, "wood");
                Box(g, new Vector3(x - 0.22f, y0 + 0.8f, z), new Vector3(0.06f, 0.7f, 2.1f), mWoodMid, false);
                Box(g, new Vector3(x, y0 + 0.22f, z - 1.0f), new Vector3(0.5f, 0.44f, 0.06f), mWoodDark, false);
                Box(g, new Vector3(x, y0 + 0.22f, z + 1.0f), new Vector3(0.5f, 0.44f, 0.06f), mWoodDark, false);
            }
        MakeFlask(g, new Vector3(29.9f, y0 + 0.49f, 59.1f));

        // altar, cross, lectern with the hymn page
        Box(g, new Vector3(36.3f, y0 + 0.55f, 57f), new Vector3(1.0f, 1.1f, 2.4f), mStone, true);
        Box(g, new Vector3(36.3f, y0 + 1.12f, 57f), new Vector3(0.9f, 0.03f, 2.3f), mCloth, false);
        Box(g, new Vector3(36.3f, y0 + 1.6f, 57f), new Vector3(0.08f, 0.9f, 0.08f), mWoodDark, false);
        Box(g, new Vector3(36.3f, y0 + 1.8f, 57f), new Vector3(0.08f, 0.08f, 0.5f), mWoodDark, false);
        Cyl(g, new Vector3(35.2f, y0 + 0.6f, 55.2f), 0.08f, 1.2f, mWoodDark, true);
        Box(g, new Vector3(35.2f, y0 + 1.25f, 55.2f), new Vector3(0.42f, 0.05f, 0.55f), mWoodDark, false).transform.rotation = Quaternion.Euler(0f, 0f, 22f);
        MakeNote(g, "hymn", new Vector3(35.2f, y0 + 1.3f, 55.2f), 90f, 0f).transform.rotation = Quaternion.Euler(0f, 90f, 22f);

        // candle puzzle: four stands, each with a relic. Order is on the hymn page: Captain, Widow, Child, Hound.
        var pg = new GameObject("CandlePuzzle"); pg.transform.SetParent(g, false);
        var puzzle = pg.AddComponent<CandlePuzzle>();
        float[] zs = { 54.7f, 56.2f, 57.8f, 59.3f };
        int[] who = { 2, 0, 3, 1 };
        var stands = new CandleStand[4];
        for (int i = 0; i < 4; i++)
        {
            stands[i] = MakeCandleStand(g, new Vector3(34.5f, y0 + 0.1f, zs[i]), who[i], puzzle);
            MakeRelic(g, who[i], new Vector3(33.8f, y0 + 0.1f, zs[i]));
        }
        puzzle.stands = stands; puzzle.order = new[] { 0, 1, 2, 3 };

        // offertory box by the door: the cottage key is inside, but the lid won't open until the candles are right
        Box(g, new Vector3(27.4f, y0 + 0.35f, 59.6f), new Vector3(0.7f, 0.5f, 0.45f), mWoodDark, true);
        var lid = Grp("Lid", g); lid.position = new Vector3(27.4f, y0 + 0.6f, 59.825f);
        Box(lid, new Vector3(0f, 0.03f, -0.225f), new Vector3(0.72f, 0.06f, 0.47f), mWoodMid, false);
        Box(lid, new Vector3(0f, 0.065f, -0.225f), new Vector3(0.3f, 0.01f, 0.03f), mBlack, false);
        var key = MakePickup(g, "cottagekey", new Vector3(27.4f, y0 + 0.62f, 59.6f), 90f);
        key.gameObject.SetActive(false);
        puzzle.lid = lid; puzzle.keyItem = key.gameObject;

        // bell tower
        float tt = 9.5f;
        Vector3 tsw = new Vector3(37f, y0, 55f), tse = new Vector3(41f, y0, 55f), tne = new Vector3(41f, y0, 59f), tnw = new Vector3(37f, y0, 59f);
        Op louver = new Op(1.2f, 2.8f, 7.0f, 9.0f);
        Wall(g, tsw, tse, tt, 0.4f, mStone, louver);
        Wall(g, tse, tne, tt, 0.4f, mStone, louver);
        Wall(g, tne, tnw, tt, 0.4f, mStone, louver);
        Box(g, new Vector3(37f, y0 + 4f + 2.75f, 57f), new Vector3(0.4f, 5.5f, 4f), mStone, true);
        var tf = Box(g, new Vector3(39f, y0 + 0.05f, 57f), new Vector3(4f, 0.1f, 4f), mStoneDark, true); Tag(tf, "stone");
        float by = y0 + 6.5f;
        var f1 = Box(g, new Vector3(37.6f, by, 57f), new Vector3(0.8f, 0.1f, 3.6f), mWoodDark, true); Tag(f1, "wood");
        var f2 = Box(g, new Vector3(39.9f, by, 57f), new Vector3(1.8f, 0.1f, 3.6f), mWoodDark, true); Tag(f2, "wood");
        var f3 = Box(g, new Vector3(38.5f, by, 57.6f), new Vector3(1f, 0.1f, 2.4f), mWoodDark, true); Tag(f3, "wood");
        var f4 = Box(g, new Vector3(38.5f, by, 55.3f), new Vector3(1f, 0.1f, 0.2f), mWoodDark, true); Tag(f4, "wood");
        Box(g, new Vector3(38.15f, y0 + 3.3f, 55.3f), new Vector3(0.05f, 6.6f, 0.05f), mWoodMid, false);
        Box(g, new Vector3(38.85f, y0 + 3.3f, 55.3f), new Vector3(0.05f, 6.6f, 0.05f), mWoodMid, false);
        for (float ly = 0.4f; ly < 6.4f; ly += 0.35f) Box(g, new Vector3(38.5f, y0 + ly, 55.3f), new Vector3(0.7f, 0.04f, 0.04f), mWoodMid, false);
        MakeClimb(g, new Vector3(38.5f, y0 + 1.2f, 55.85f), new Vector3(1f, 2.4f, 0.8f), new Vector3(38.5f, y0 + 6.6f, 57.2f), 0f, "CLIMB UP");
        MakeClimb(g, new Vector3(38.5f, by + 0.9f, 56.7f), new Vector3(1f, 1.6f, 0.6f), new Vector3(38.5f, y0 + 0.15f, 56.7f), 180f, "CLIMB DOWN");
        Surfaces.Metal(new Color(0.25f, 0.2f, 0.1f), 0.5f);
        MeshObj(g, MeshKit.Cone(0.5f, 0.8f, 14), new Vector3(39f, y0 + 7.15f, 57f), Quaternion.identity, Vector3.one, Surfaces.Metal(new Color(0.28f, 0.22f, 0.1f), 0.5f), false);
        Cyl(g, new Vector3(39f, y0 + 7.0f, 57f), 0.06f, 0.5f, mIron);
        Box(g, new Vector3(39f, y0 + 8.4f, 57f), new Vector3(3.6f, 0.2f, 0.2f), mWoodDark, false);
        Cyl(g, new Vector3(39f, y0 + 8.0f, 57f), 0.02f, 0.8f, mRope);
        MeshObj(g, MeshKit.Cone(3.7f, 3.2f, 4), new Vector3(39f, y0 + tt, 57f), Quaternion.Euler(0f, 45f, 0f), Vector3.one, mRoof, false);
        MakePickup(g, "crank", new Vector3(40.2f, y0 + 6.6f, 58.2f), 30f);
        MakeNote(g, "bell", new Vector3(37.7f, y0 + 6.6f, 57.8f), 30f);

        MakeLampPost(g, Ground(24.2f, 53.2f), true, Ground(24.6f, 55.2f, 0.05f), 90f);
        AddZone("chapel", new Vector3(31.5f, y0 + 2f, 57f), new Vector3(11f, 4f, 7f), 0.28f);
        AddZone("belltower", new Vector3(39f, y0 + 5f, 57f), new Vector3(4f, 10f, 4f), 0.42f);
    }

    static void MakeClimb(Transform g, Vector3 pos, Vector3 size, Vector3 dest, float yaw, string label)
    {
        var go = new GameObject("Climb");
        go.transform.SetParent(g, false); go.transform.position = pos;
        var bc = go.AddComponent<BoxCollider>(); bc.size = size;
        var cl = go.AddComponent<ClimbLink>();
        cl.dest = dest; cl.destYaw = yaw; cl.prompt = label;
    }

    // ------------------------------------------------------------------ keeper's cottage
    static void BuildCottage()
    {
        var g = Grp("Cottage", Root);
        float y0 = 4.0f, wh = 2.8f, th = 0.3f;
        Vector3 sw = new Vector3(-32.5f, y0, 56f), se = new Vector3(-23.5f, y0, 56f), ne = new Vector3(-23.5f, y0, 64f), nw = new Vector3(-32.5f, y0, 64f);
        Material wm = mPlasterBlue;
        var warm = Surfaces.Glow(new Color(1.5f, 0.85f, 0.38f));

        Wall(g, sw, se, wh, th, wm, new Op(2.0f, 3.4f, 1.0f, 2.1f), new Op(6.0f, 7.4f, 1.0f, 2.1f));
        Window(g, sw, se, 2.0f, 3.4f, 1.0f, 2.1f, mWoodDark); Window(g, sw, se, 6.0f, 7.4f, 1.0f, 2.1f, mWoodDark);
        Wall(g, se, ne, wh, th, wm, new Op(3.5f, 4.5f, 0f, 2.15f), new Op(5.8f, 7.0f, 1.0f, 2.1f));
        Window(g, se, ne, 5.8f, 7.0f, 1.0f, 2.1f, mWoodDark, warm);
        Wall(g, ne, nw, wh, th, wm, new Op(2.0f, 3.4f, 1.0f, 2.1f), new Op(6.0f, 7.4f, 1.0f, 2.1f));
        Window(g, ne, nw, 2.0f, 3.4f, 1.0f, 2.1f, mWoodDark); Window(g, ne, nw, 6.0f, 7.4f, 1.0f, 2.1f, mWoodDark);
        Wall(g, nw, sw, wh, th, wm, new Op(3.0f, 4.4f, 1.0f, 2.1f));
        Window(g, nw, sw, 3.0f, 4.4f, 1.0f, 2.1f, mWoodDark);
        var front = MakeDoor(g, new Vector3(-23.5f, y0, 59.5f), Vector3.forward, 1.0f, 2.15f, mWoodDark, "cottagekey", "LOCKED   -   THE KEEPER'S COTTAGE", new Vector3(-26f, y0, 60f));
        var dcl = front.gameObject.AddComponent<DoorCloser>(); dcl.door = front; dcl.delay = 12f;

        Wall(g, new Vector3(-28f, y0, 56f), new Vector3(-28f, y0, 64f), wh, 0.2f, mPlaster, new Op(3.3f, 4.3f, 0f, 2.1f));
        MakeDoor(g, new Vector3(-28f, y0, 59.3f), Vector3.forward, 1.0f, 2.1f, mWoodDark, null, "", new Vector3(-30f, y0, 60f));
        var floor = Box(g, new Vector3(-28f, y0 + 0.05f, 60f), new Vector3(9f, 0.1f, 8f), mFloorWood, true); Tag(floor, "wood");

        // ceiling / attic floor with a hatch
        float cy = y0 + 2.9f;
        foreach (var c in new[] { new Vector4(-30.6f, 60f, 3.8f, 8f), new Vector4(-25.4f, 60f, 3.8f, 8f), new Vector4(-28f, 61.05f, 1.4f, 5.9f), new Vector4(-28f, 56.45f, 1.4f, 0.9f) })
        {
            var cb = Box(g, new Vector3(c.x, cy, c.y), new Vector3(c.z, 0.2f, c.w), mWoodDark, true); Tag(cb, "wood");
        }
        MeshObj(g, MeshKit.Gable(10.2f, 2.6f, 9f), new Vector3(-28f, y0 + wh, 60f), Quaternion.identity, Vector3.one, mRoof, true);
        Box(g, new Vector3(-24.5f, y0 + 4f, 62f), new Vector3(0.7f, 3.0f, 0.7f), mStone, false);

        // hatch ladder
        Box(g, new Vector3(-28.4f, y0 + 1.5f, 57.0f), new Vector3(0.05f, 3.0f, 0.05f), mWoodMid, false);
        Box(g, new Vector3(-27.6f, y0 + 1.5f, 57.0f), new Vector3(0.05f, 3.0f, 0.05f), mWoodMid, false);
        for (float ly = 0.3f; ly < 3.0f; ly += 0.33f) Box(g, new Vector3(-28f, y0 + ly, 57.0f), new Vector3(0.8f, 0.04f, 0.04f), mWoodMid, false);
        MakeClimb(g, new Vector3(-28f, y0 + 1.2f, 56.6f), new Vector3(1.2f, 2.4f, 0.7f), new Vector3(-28f, y0 + 3.05f, 60.4f), 0f, "CLIMB UP");
        MakeClimb(g, new Vector3(-28f, y0 + 3.7f, 58.6f), new Vector3(1.2f, 1.4f, 0.6f), new Vector3(-26.4f, y0 + 0.15f, 58.4f), 90f, "CLIMB DOWN");

        // ---- kitchen
        var table = Box(g, new Vector3(-26.2f, y0 + 0.75f, 60.9f), new Vector3(1.3f, 0.06f, 0.9f), mWoodMid, true);
        foreach (var lx in new[] { -26.75f, -25.65f }) foreach (var lz in new[] { 60.55f, 61.25f })
            Box(g, new Vector3(lx, y0 + 0.4f, lz), new Vector3(0.07f, 0.72f, 0.07f), mWoodDark, false);
        for (int i = 0; i < 4; i++)
        {
            float px = -26.2f + (i % 2 == 0 ? -0.35f : 0.35f), pz = 60.9f + (i < 2 ? -0.22f : 0.22f);
            Cyl(g, new Vector3(px, y0 + 0.79f, pz), 0.11f, 0.015f, mBone);
        }
        Vector3[] cp = { new Vector3(-26.2f, y0, 61.9f), new Vector3(-26.2f, y0, 59.9f), new Vector3(-27.3f, y0, 60.9f), new Vector3(-25.1f, y0, 60.9f) };
        float[] cyaw = { 180f, 0f, 90f, 270f };
        var chairs = new Transform[4];
        for (int i = 0; i < 4; i++)
        {
            var c = Grp("Chair", g); c.position = cp[i]; c.rotation = Quaternion.Euler(0f, cyaw[i], 0f);
            Box(c, new Vector3(0f, 0.45f, 0f), new Vector3(0.42f, 0.05f, 0.42f), mWoodMid, true);
            Box(c, new Vector3(0f, 0.78f, -0.2f), new Vector3(0.42f, 0.6f, 0.05f), mWoodMid, false);
            foreach (var lx in new[] { -0.18f, 0.18f }) foreach (var lz in new[] { -0.18f, 0.18f })
                Box(c, new Vector3(lx, 0.22f, lz), new Vector3(0.05f, 0.44f, 0.05f), mWoodDark, false);
            chairs[i] = c;
        }
        var turner = g.gameObject.AddComponent<ChairTurner>();
        turner.chairs = chairs; turner.faceTarget = new Vector3(-23.5f, y0 + 0.5f, 60f);
        MakeNote(g, "diary", new Vector3(-26.4f, y0 + 0.79f, 61.1f), 15f);
        Box(g, new Vector3(-24.25f, y0 + 0.5f, 63.2f), new Vector3(0.7f, 1.0f, 0.6f), mIron, true);
        Cyl(g, new Vector3(-24.25f, y0 + 2.0f, 63.2f), 0.07f, 2.0f, mIron, false);
        Box(g, new Vector3(-26.6f, y0 + 1.0f, 63.65f), new Vector3(1.2f, 2.0f, 0.4f), mWoodDark, true);
        MakeFlask(g, new Vector3(-26.9f, y0 + 2.02f, 63.6f));
        var wl = new GameObject("WindowLight").AddComponent<Light>();
        wl.transform.SetParent(g, false); wl.transform.position = new Vector3(-24.5f, y0 + 1.6f, 62.4f);
        wl.type = LightType.Point; wl.range = 6.5f; wl.intensity = 1.3f; wl.color = new Color(1f, 0.62f, 0.3f);
        var wf = wl.gameObject.AddComponent<Flicker>(); wf.target = wl; wf.baseIntensity = 1.3f; wf.amount = 0.12f; wf.speed = 2.5f;

        // ---- child's room
        Box(g, new Vector3(-31.85f, y0 + 0.25f, 57.2f), new Vector3(1.0f, 0.3f, 2.0f), mWoodDark, true);
        Box(g, new Vector3(-31.85f, y0 + 0.46f, 57.2f), new Vector3(0.9f, 0.12f, 1.9f), mBlanket, false);
        Box(g, new Vector3(-31.85f, y0 + 0.57f, 56.5f), new Vector3(0.6f, 0.1f, 0.35f), mBone, false);
        MakePickup(g, "towerkey", new Vector3(-31.85f, y0 + 0.66f, 56.6f), 90f);
        Box(g, new Vector3(-30.0f, y0 + 0.25f, 63.4f), new Vector3(0.8f, 0.5f, 0.45f), mWoodMid, true);
        var horse = Grp("RockingHorse", g); horse.position = new Vector3(-31.2f, y0 + 0.1f, 62.3f); horse.rotation = Quaternion.Euler(0f, 90f, 0f);
        Box(horse, new Vector3(-0.15f, 0f, 0f), new Vector3(0.05f, 0.06f, 1.0f), mWoodMid, false);
        Box(horse, new Vector3(0.15f, 0f, 0f), new Vector3(0.05f, 0.06f, 1.0f), mWoodMid, false);
        Box(horse, new Vector3(0f, 0.4f, 0f), new Vector3(0.28f, 0.34f, 0.7f), mWoodPale, true);
        BoxE(horse, new Vector3(0f, 0.72f, 0.4f), new Vector3(0.18f, 0.34f, 0.22f), new Vector3(25f, 0f, 0f), mWoodPale, false);
        Box(horse, new Vector3(0f, 0.8f, 0.22f), new Vector3(0.05f, 0.2f, 0.2f), mShroud, false);
        var rocker = horse.gameObject.AddComponent<Rocker>();
        WallNote(g, "drawing", new Vector3(-31.8f, y0 + 1.4f, 63.83f), Vector3.back);

        // wet footprints from the front door to the bed
        var trail = new GameObject("Footprints").AddComponent<FootprintTrail>();
        trail.transform.SetParent(g, false);
        Vector3[] pts = { new Vector3(-24.2f, 0f, 60.0f), new Vector3(-28.0f, 0f, 59.8f), new Vector3(-31.0f, 0f, 58.0f) };
        var prints = new List<Transform>();
        var fpMat = Surfaces.Alpha(Surfaces.Footprint(), new Color(0.03f, 0.05f, 0.06f, 0.9f));
        for (int i = 0; i < 14; i++)
        {
            float t = i / 13f * 2f;
            int seg = t < 1f ? 0 : 1;
            float lt = t < 1f ? t : t - 1f;
            Vector3 a = pts[seg], b = pts[seg + 1];
            Vector3 d = (b - a).normalized;
            Vector3 pos = Vector3.Lerp(a, b, lt) + new Vector3(-d.z, 0f, d.x) * (i % 2 == 0 ? 0.12f : -0.12f);
            var q = GameObject.CreatePrimitive(PrimitiveType.Quad);
            Object.Destroy(q.GetComponent<Collider>());
            q.transform.SetParent(trail.transform, false);
            q.transform.position = new Vector3(pos.x, y0 + 0.108f, pos.z);
            q.transform.rotation = Quaternion.Euler(90f, Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg, 0f);
            q.transform.localScale = new Vector3(0.2f, 0.34f, 1f);
            var qr = q.GetComponent<Renderer>(); qr.sharedMaterial = fpMat; qr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            prints.Add(q.transform);
        }
        trail.prints = prints.ToArray();
        foreach (var pt in prints) pt.gameObject.SetActive(false);

        // ---- attic
        float ay = y0 + 3.0f;
        Box(g, new Vector3(-28f, ay + 0.25f, 62.8f), new Vector3(0.9f, 0.5f, 0.5f), mWoodMid, true);
        Box(g, new Vector3(-28f, ay + 0.52f, 62.55f), new Vector3(0.92f, 0.04f, 0.3f), mWoodDark, false);
        MakePickup(g, "mantle", new Vector3(-28f, ay + 0.55f, 62.8f), 0f);
        MakeNote(g, "mantle", new Vector3(-27.2f, ay + 0.03f, 62.4f), 10f);
        Box(g, new Vector3(-29.0f, ay + 0.3f, 62.6f), new Vector3(0.6f, 0.6f, 0.6f), mWoodPale, true);
        Box(g, new Vector3(-27.0f, ay + 0.2f, 61.5f), new Vector3(0.5f, 0.4f, 0.4f), mWoodPale, true);
        // a dressmaker's form, standing in the dust with its back to the hatch
        var man = Grp("Mannequin", g); man.position = new Vector3(-29.0f, ay, 61.2f); man.rotation = Quaternion.Euler(0f, 195f, 0f);
        var mm = Surfaces.Cloth(new Color(0.5f, 0.45f, 0.38f));
        Cyl(man, new Vector3(0f, 0.55f, 0f), 0.03f, 1.1f, mIron);
        MeshObj(man, MeshKit.Cone(0.34f, 0.95f, 12), new Vector3(0f, 0.12f, 0f), Quaternion.identity, Vector3.one, mm, false);
        Cyl(man, new Vector3(0f, 1.2f, 0f), 0.15f, 0.4f, mm);
        Sph(man, new Vector3(0f, 1.5f, 0f), 0.09f, mm);

        MakeLampPost(g, Ground(-21.3f, 63.4f), true, Ground(-21.6f, 61.3f, 0.05f), 270f);
        MakeFlask(g, Ground(-33.5f, 57.2f, 0.02f));

        // zones: the room and attic add dread, the kitchen sets up the chair event
        Vector3 tablePos = new Vector3(-26.2f, y0 + 0.8f, 60.9f);
        bool turned = false;
        AddZone("kitchen", new Vector3(-25.75f, y0 + 1.5f, 60f), new Vector3(4.4f, 3f, 7.8f), 0.04f, null, () =>
        {
            if (turned) return;
            turned = true;
            Later(tablePos, 6f, () => turner.Turn());
        });
        AddZone("childroom", new Vector3(-30.25f, y0 + 1.5f, 60f), new Vector3(4.4f, 3f, 7.8f), 0.4f, () =>
        {
            rocker.active = true;
            Later(new Vector3(-27f, y0, 60f), 3f, () => trail.Reveal());
        }, null, true);
        AddZone("attic", new Vector3(-28f, ay + 1.2f, 60f), new Vector3(8f, 2.5f, 8f), 0.35f);
    }

    // ------------------------------------------------------------------ boathouse
    static void BuildBoathouse()
    {
        var g = Grp("Boathouse", Root);
        float y0 = 1.05f, wh = 3.2f, th = 0.25f;
        Vector3 sw = new Vector3(-42.5f, y0, 18.5f), se = new Vector3(-33.5f, y0, 18.5f), ne = new Vector3(-33.5f, y0, 25.5f), nw = new Vector3(-42.5f, y0, 25.5f);
        Wall(g, sw, se, wh, th, mWoodDark, new Op(3.0f, 4.2f, 1.4f, 2.4f));
        Window(g, sw, se, 3.0f, 4.2f, 1.4f, 2.4f, mWoodMid);
        Wall(g, se, ne, wh, th, mWoodDark, new Op(2.9f, 4.1f, 0f, 2.4f));
        Wall(g, ne, nw, wh, th, mWoodDark, new Op(3.0f, 4.2f, 1.4f, 2.4f));
        Window(g, ne, nw, 3.0f, 4.2f, 1.4f, 2.4f, mWoodMid);
        Wall(g, nw, sw, wh, th, mWoodDark, new Op(2.0f, 5.0f, 0f, 2.9f));
        MakeDoor(g, new Vector3(-33.5f, y0, 21.4f), Vector3.forward, 1.2f, 2.4f, mWoodMid, null, "", new Vector3(-38f, y0, 22f));
        // the big sea doors, shut and swollen
        Box(g, new Vector3(-42.5f, y0 + 1.45f, 22.75f), new Vector3(0.14f, 2.9f, 1.5f), mWoodMid, true);
        Box(g, new Vector3(-42.5f, y0 + 1.45f, 21.25f), new Vector3(0.14f, 2.9f, 1.5f), mWoodMid, true);
        Box(g, new Vector3(-42.42f, y0 + 1.45f, 22.0f), new Vector3(0.05f, 2.9f, 0.04f), mBlack, false);
        var floor = Box(g, new Vector3(-38f, y0 + 0.05f, 22f), new Vector3(9f, 0.1f, 7f), mFloorWood, true); Tag(floor, "wood");
        MeshObj(g, MeshKit.Gable(7.9f, 1.7f, 10.0f), new Vector3(-38f, y0 + wh, 22f), Quaternion.Euler(0f, 90f, 0f), Vector3.one, mRoof, true);

        // a rowing boat on trestles
        MakeBoat(g, new Vector3(-38f, y0 + 0.85f, 21.8f), 90f, 0f);
        Box(g, new Vector3(-39.3f, y0 + 0.4f, 21.8f), new Vector3(0.15f, 0.8f, 1.2f), mWoodDark, false);
        Box(g, new Vector3(-36.7f, y0 + 0.4f, 21.8f), new Vector3(0.15f, 0.8f, 1.2f), mWoodDark, false);
        var bc = Box(g, new Vector3(-38f, y0 + 1.1f, 21.8f), new Vector3(3.4f, 0.9f, 1.4f), mWoodDark, true);
        bc.GetComponent<Renderer>().enabled = false;

        // bench, shelf, oil can
        Box(g, new Vector3(-39f, y0 + 0.45f, 19.2f), new Vector3(2.4f, 0.9f, 0.7f), mWoodMid, true);
        MakeNote(g, "boatlog", new Vector3(-39.2f, y0 + 0.93f, 19.2f), -20f);
        Box(g, new Vector3(-38f, y0 + 1.3f, 25.2f), new Vector3(3.2f, 0.06f, 0.4f), mWoodDark, false);
        MakePickup(g, "oil", new Vector3(-37.0f, y0 + 1.33f, 25.2f), 20f);
        Cyl(g, new Vector3(-40.5f, y0 + 1.5f, 25.2f), 0.1f, 0.3f, mRust, false);
        Cyl(g, new Vector3(-34.4f, y0 + 0.45f, 24.6f), 0.33f, 0.9f, mWoodDark, true);
        Cyl(g, new Vector3(-35.1f, y0 + 0.45f, 25.1f), 0.33f, 0.9f, mRust, true);
        Box(g, new Vector3(-41.6f, y0 + 0.4f, 19.5f), new Vector3(0.8f, 0.8f, 0.8f), mWoodMid, true);
        Box(g, new Vector3(-41.5f, y0 + 1.1f, 19.6f), new Vector3(0.6f, 0.6f, 0.6f), mWoodPale, true);
        BoxE(g, new Vector3(-36f, y0 + 2.2f, 19.0f), new Vector3(1.8f, 1.4f, 0.04f), new Vector3(0f, 0f, 4f), mRope, false);
        BoxE(g, new Vector3(-40.5f, y0 + 2.3f, 24.5f), new Vector3(1.6f, 1.2f, 0.04f), new Vector3(0f, 90f, -3f), mRope, false);
        for (int i = 0; i < 3; i++)
        {
            float hx = -40f + i * 2.6f;
            Cyl(g, new Vector3(hx, y0 + 2.8f, 22f), 0.008f, 0.8f, mRope, false);
            Box(g, new Vector3(hx, y0 + 2.3f, 22f), new Vector3(0.16f, 0.24f, 0.16f), Surfaces.Glow(new Color(0.05f, 0.05f, 0.05f)), false);
        }
        MakeFlask(g, new Vector3(-34.3f, y0 + 0.12f, 19.2f));

        AddZone("boathouse", new Vector3(-38f, y0 + 1.5f, 22f), new Vector3(9f, 3f, 7f), 0.5f, () =>
        {
            if (GameManager.I != null) GameManager.I.StartCoroutine(WaitKnock(new Vector3(-42.6f, y0 + 1.5f, 22f)));
        }, null, true);
    }

    static IEnumerator WaitKnock(Vector3 p)
    {
        yield return new WaitForSeconds(7f);
        yield return KnockSeq(p, 3, 1.3f);
    }
}
