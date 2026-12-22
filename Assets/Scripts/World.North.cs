using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

public static partial class World
{
    static void Tally(Transform g, Vector3 origin, int count)
    {
        for (int i = 0; i < count; i++)
        {
            int grp = i / 5, k = i % 5;
            float gx = origin.x + grp * 0.62f;
            if (k < 4) Box(g, new Vector3(gx + k * 0.1f, origin.y, origin.z), new Vector3(0.025f, 0.3f, 0.012f), mChalk, false);
            else BoxE(g, new Vector3(gx + 0.15f, origin.y, origin.z), new Vector3(0.025f, 0.5f, 0.012f), new Vector3(0f, 0f, 70f), mChalk, false);
        }
    }

    static Transform MakeChair(Transform g, Vector3 pos, float yaw)
    {
        var c = Grp("Chair", g);
        c.position = pos; c.rotation = Quaternion.Euler(0f, yaw, 0f);
        Box(c, new Vector3(0f, 0.4f, 0f), new Vector3(0.4f, 0.05f, 0.4f), mWoodMid, false);
        Box(c, new Vector3(0f, 0.68f, -0.18f), new Vector3(0.4f, 0.5f, 0.05f), mWoodMid, false);
        foreach (var lx in new[] { -0.16f, 0.16f }) foreach (var lz in new[] { -0.16f, 0.16f })
            Box(c, new Vector3(lx, 0.2f, lz), new Vector3(0.05f, 0.4f, 0.05f), mWoodDark, false);
        return c;
    }

    static void MakeDesk(Transform g, Vector3 pos)
    {
        Box(g, pos + new Vector3(0f, 0.62f, 0f), new Vector3(0.9f, 0.06f, 0.5f), mWoodPale, true);
        foreach (var lx in new[] { -0.4f, 0.4f }) foreach (var lz in new[] { -0.2f, 0.2f })
            Box(g, pos + new Vector3(lx, 0.3f, lz), new Vector3(0.05f, 0.6f, 0.05f), mWoodDark, false);
    }

    static void BuildTideCircle()
    {
        var g = Grp("TideCircle", Root);
        float cx = 40f, cz = 168f, y0 = 4.6f;
        var circle = new GameObject("StoneCircle");
        circle.transform.SetParent(g, false);
        var sc = circle.AddComponent<StoneCircle>();
        sc.eyeOn = mEyeOn;
        int n = 7;
        var stones = new StoneTurner[n];
        int[] startSteps = { 3, 5, 1, 6, 2, 4, 7 };
        for (int i = 0; i < n; i++)
        {
            float ang = i * 360f / n * Mathf.Deg2Rad + 0.3f;
            Vector3 pos = new Vector3(cx + Mathf.Sin(ang) * 9.5f, y0, cz + Mathf.Cos(ang) * 9.5f);
            var s = Grp("Stone", g);
            s.position = pos;
            var slab = Box(s, new Vector3(0f, 1.7f, 0f), new Vector3(1.5f, 3.4f, 0.7f), i % 2 == 0 ? mStone : mStoneDark, true);
            Tag(slab, "stone");
            Box(s, new Vector3(0f, 3.5f, 0f), new Vector3(1.7f, 0.18f, 0.9f), mStoneDark, false);
            Box(s, new Vector3(0f, 1.4f, 0.36f), new Vector3(0.1f, 2.2f, 0.04f), mWhite, false);
            var eye = Box(s, new Vector3(0f, 2.6f, 0.37f), new Vector3(0.55f, 0.13f, 0.04f), mEyeOff, false);
            NoShadow(eye);
            var st = s.gameObject.AddComponent<StoneTurner>();
            st.circle = sc; st.steps = startSteps[i];
            Vector3 toC = new Vector3(cx, y0, cz) - pos;
            st.inwardYaw = Mathf.Atan2(toC.x, toC.z) * Mathf.Rad2Deg;
            st.eye = eye.GetComponent<Renderer>();
            stones[i] = st;
        }
        sc.stones = stones;

        var altar = Cyl(g, new Vector3(cx, y0 + 0.5f, cz), 1.3f, 1.0f, mStoneDark, true);
        Tag(altar, "stone");
        Cyl(g, new Vector3(cx, y0 + 1.02f, cz), 0.95f, 0.06f, mBlack);
        var lid = Box(g, new Vector3(cx, y0 + 1.1f, cz), new Vector3(1.7f, 0.18f, 1.7f), mStone, true);
        Tag(lid, "stone");
        var key = MakePickup(g, "schoolkey", new Vector3(cx, y0 + 1.0f, cz), 0f);
        key.gameObject.SetActive(false);
        sc.lid = lid.transform; sc.reward = key.gameObject;

        var rm = MeshKit.Rock(7, 0.7f);
        for (int i = 0; i < 10; i++)
        {
            float a = Rnd(0f, 6.28f), r = Rnd(4f, 11.5f);
            Vector3 p = new Vector3(cx + Mathf.Sin(a) * r, y0 - 0.05f, cz + Mathf.Cos(a) * r);
            float s = Rnd(0.2f, 0.45f);
            MeshObj(g, rm, p, Quaternion.Euler(0f, Rnd(0f, 360f), 0f), new Vector3(s, s, s), mStoneDark, false);
        }

        Vector3 pp = Ground(cx, cz - 13.5f);
        Cyl(g, pp + new Vector3(0f, 0.8f, 0f), 0.06f, 1.6f, mWoodDark);
        Box(g, pp + new Vector3(0f, 1.4f, -0.04f), new Vector3(0.6f, 0.5f, 0.04f), mWoodPale, false);
        WallNote(g, "stones", pp + new Vector3(0f, 1.4f, -0.08f), Vector3.back);
        MakeLampPost(g, Ground(cx - 6f, cz - 15f), true, Ground(cx - 5f, cz - 14f, 0.05f), 0f);
        MakeFlask(g, Ground(cx + 5f, cz - 14f, 0.02f));
        Wicker(g, Ground(cx + 14f, cz + 2f), 270f, 1f);
        Wicker(g, Ground(cx - 14f, cz + 6f), 90f, 1.05f);
        AddZone("tidecircle", new Vector3(cx, y0 + 2f, cz), new Vector3(24f, 6f, 24f), 0.3f, Thought("Every stone is looking at something different."), null, true);
    }

    static void BuildSchool()
    {
        var g = Grp("School", Root);
        float y0 = 4.4f, wh = 2.9f, th = 0.25f;
        Vector3 sw = new Vector3(-40f, y0, 161f), se = new Vector3(-28f, y0, 161f), ne = new Vector3(-28f, y0, 169f), nw = new Vector3(-40f, y0, 169f);
        Wall(g, sw, se, wh, th, mWoodMid, new Op(2.0f, 3.2f, 1.0f, 2.2f), new Op(5.0f, 6.1f, 0f, 2.2f), new Op(8.8f, 10.0f, 1.0f, 2.2f));
        Window(g, sw, se, 2.0f, 3.2f, 1.0f, 2.2f, mWoodDark);
        Window(g, sw, se, 8.8f, 10.0f, 1.0f, 2.2f, mWoodDark);
        Wall(g, se, ne, wh, th, mWoodMid, new Op(2.0f, 3.2f, 1.0f, 2.2f), new Op(4.8f, 6.0f, 1.0f, 2.2f));
        Window(g, se, ne, 2.0f, 3.2f, 1.0f, 2.2f, mWoodDark);
        Window(g, se, ne, 4.8f, 6.0f, 1.0f, 2.2f, mWoodDark);
        Wall(g, ne, nw, wh, th, mWoodMid);
        Wall(g, nw, sw, wh, th, mWoodMid, new Op(2.0f, 3.2f, 1.0f, 2.2f), new Op(4.8f, 6.0f, 1.0f, 2.2f));
        Window(g, nw, sw, 2.0f, 3.2f, 1.0f, 2.2f, mWoodDark);
        Window(g, nw, sw, 4.8f, 6.0f, 1.0f, 2.2f, mWoodDark);
        MakeDoor(g, new Vector3(-35f, y0, 161f), Vector3.right, 1.1f, 2.2f, mWoodDark, "schoolkey", "LOCKED   -   THE SCHOOLHOUSE", new Vector3(-34f, y0, 164f));
        var floor = Box(g, new Vector3(-34f, y0 + 0.05f, 165f), new Vector3(12f, 0.1f, 8f), mFloorWood, true); Tag(floor, "wood"); ArchFloor(floor);
        MeshObj(g, MeshKit.Gable(8.8f, 2.2f, 12.9f), new Vector3(-34f, y0 + wh, 165f), Quaternion.Euler(0f, 90f, 0f), Vector3.one, mRoof, true); ArchRoof(g, 8.8f, 2.2f, 12.9f, new Vector3(-34f, y0 + wh, 165f), Quaternion.Euler(0f, 90f, 0f));
        float by = y0 + wh + 2.0f;
        foreach (var bx in new[] { -34.5f, -33.5f }) foreach (var bz in new[] { 164.5f, 165.5f })
            Box(g, new Vector3(bx, by + 0.45f, bz), new Vector3(0.1f, 0.9f, 0.1f), mWoodDark, false);
        MeshObj(g, MeshKit.Cone(1.0f, 0.9f, 4), new Vector3(-34f, by + 0.9f, 165f), Quaternion.Euler(0f, 45f, 0f), Vector3.one, mRoof, false);
        ArchSpire(g, new Vector3(-34f, by + 0.9f, 165f), 0.71f, 0.9f);
        Cyl(g, new Vector3(-34f, by + 0.5f, 165f), 0.22f, 0.3f, mBrass);

        Box(g, new Vector3(-34f, y0 + 1.75f, 168.78f), new Vector3(6.2f, 1.5f, 0.06f), mSlate, false);
        Box(g, new Vector3(-34f, y0 + 2.53f, 168.76f), new Vector3(6.4f, 0.06f, 0.08f), mWoodDark, false);
        Box(g, new Vector3(-34f, y0 + 0.97f, 168.76f), new Vector3(6.4f, 0.06f, 0.14f), mWoodDark, false);
        float cz = 168.74f;
        Sph(g, new Vector3(-37.2f, y0 + 2.28f, cz), 0.05f, mChalk);
        Box(g, new Vector3(-37.2f, y0 + 2.16f, cz), new Vector3(0.04f, 0.16f, 0.012f), mChalk, false);
        Tally(g, new Vector3(-36.5f, y0 + 2.2f, cz), 4);
        Box(g, new Vector3(-37.2f, y0 + 1.8f, cz), new Vector3(0.12f, 0.16f, 0.012f), mChalk, false);
        Box(g, new Vector3(-37.2f, y0 + 1.8f, cz - 0.003f), new Vector3(0.06f, 0.1f, 0.012f), mSlate, false);
        Tally(g, new Vector3(-36.5f, y0 + 1.8f, cz), 1);
        for (int i = 0; i < 3; i++)
            BoxE(g, new Vector3(-37.28f + i * 0.08f, y0 + 1.4f + (i % 2) * 0.05f, cz), new Vector3(0.1f, 0.025f, 0.012f), new Vector3(0f, 0f, i % 2 == 0 ? 35f : -35f), mChalk, false);
        Tally(g, new Vector3(-36.5f, y0 + 1.4f, cz), 7);

        MakeDesk(g, new Vector3(-34f, y0, 167.4f));
        Box(g, new Vector3(-34f, y0 + 0.6f, 167.1f), new Vector3(1.7f, 0.5f, 0.04f), mWoodDark, false);
        MakeNote(g, "school1", new Vector3(-33.2f, y0 + 0.68f, 167.4f), 15f);
        Box(g, new Vector3(-34.7f, y0 + 1.0f, 167.5f), new Vector3(1.1f, 0.5f, 0.45f), mIron, true);
        var lbLid = Box(g, new Vector3(-34.7f, y0 + 1.27f, 167.5f), new Vector3(1.12f, 0.06f, 0.47f), mIron, true);
        var dial = DialLock.Build(g, new Vector3(-34.7f, y0 + 1.0f, 167.24f), 0f, new[] { 4, 1, 7 });
        var hk = MakePickup(g, "hollowkey", new Vector3(-34.7f, y0 + 1.3f, 167.5f), 0f);
        hk.gameObject.SetActive(false);
        Vector3 bellPos = new Vector3(-34f, by + 0.6f, 165f);
        dial.onOpen = () =>
        {
            lbLid.SetActive(false);
            hk.gameObject.SetActive(true);
            AudioDirector.Play("bell", bellPos, 0.9f, 1f, 120f);
            GameManager.I.Say("Somewhere above you a bell rings once. Nothing was swinging.", 5f);
        };

        var chair = MakeChair(g, new Vector3(-34f, y0, 168.3f), 180f);
        var doll = Grp("Doll", g);
        doll.position = new Vector3(-34f, y0 + 0.45f, 168.3f);
        doll.rotation = Quaternion.Euler(0f, 180f, 0f);
        Cyl(doll, new Vector3(0f, 0.18f, 0f), 0.09f, 0.34f, mBlanket);
        Sph(doll, new Vector3(0f, 0.42f, 0f), 0.08f, mBone);
        Sph(doll, new Vector3(-0.03f, 0.44f, 0.07f), 0.015f, mBlack);
        Sph(doll, new Vector3(0.03f, 0.44f, 0.07f), 0.015f, mBlack);
        var shift = doll.gameObject.AddComponent<UnseenShift>();
        shift.rotateBy = new Vector3(0f, 180f, 0f); shift.radius = 10f; shift.minDelay = 6f; shift.sound = "creak";

        var chairs = new List<Transform>();
        float[] dx = { -38.2f, -36.2f, -31.8f, -29.8f };
        float[] dz = { 163.2f, 165.4f };
        foreach (float zz in dz)
            foreach (float xx in dx)
            {
                MakeDesk(g, new Vector3(xx, y0, zz));
                chairs.Add(MakeChair(g, new Vector3(xx, y0, zz - 0.6f), 0f));
            }
        MakeNote(g, "school2", new Vector3(-29.8f, y0 + 0.66f, 165.4f), 30f);
        var turner = g.gameObject.AddComponent<ChairTurner>();
        turner.chairs = chairs.ToArray();
        turner.faceTarget = new Vector3(-34.45f, y0 + 0.5f, 161f);

        Box(g, new Vector3(-39.85f, y0 + 1.55f, 165f), new Vector3(0.1f, 0.05f, 6f), mWoodDark, false);
        for (int i = 0; i < 8; i++)
        {
            if (i == 5) continue;
            Box(g, new Vector3(-39.7f, y0 + 1.2f, 162.2f + i * 0.7f), new Vector3(0.08f, 0.6f, 0.24f), i % 2 == 0 ? mCloth : mBlanket, false);
        }
        MakeFlask(g, new Vector3(-29f, y0 + 0.1f, 168.3f));
        MakeLampPost(g, Ground(-30f, 156f), true, Ground(-31f, 157f, 0.05f), 0f);
        Wicker(g, Ground(-44f, 160f), 60f, 1f);

        Vector3 turnPoint = new Vector3(-34f, y0 + 0.5f, 165f);
        AddZone("school", new Vector3(-34f, y0 + 1.5f, 165f), new Vector3(12f, 3f, 8f), 0.35f, () =>
        {
            GameManager.I.Say("Small desks. Small chairs. Someone has been taking the register.", 5f);
            Later(turnPoint, 8f, () => turner.Turn());
        }, null, true);
    }

    static void BuildCannery()
    {
        var g = Grp("Cannery", Root);
        var vis = Grp("Vis", g);
        float y0 = 2.0f, wh = 3.4f, th = 0.25f;
        Vector3 sw = new Vector3(54f, y0, 189f), se = new Vector3(70f, y0, 189f), ne = new Vector3(70f, y0, 199f), nw = new Vector3(54f, y0, 199f);
        Wall(g, sw, se, wh, th, mRust, new Op(4f, 6f, 0f, 2.6f), new Op(8f, 9.5f, 1.4f, 2.6f), new Op(11f, 12.5f, 1.4f, 2.6f));
        Window(g, sw, se, 8f, 9.5f, 1.4f, 2.6f, mIron);
        Window(g, sw, se, 11f, 12.5f, 1.4f, 2.6f, mIron);
        Wall(g, se, ne, wh, th, mRust, new Op(2f, 3.2f, 1.2f, 2.4f));
        Window(g, se, ne, 2f, 3.2f, 1.2f, 2.4f, mIron);
        Wall(g, ne, nw, wh, th, mRust, new Op(7f, 9f, 0f, 2.6f));
        Wall(g, nw, sw, wh, th, mRust, new Op(2f, 3.5f, 1.2f, 2.4f), new Op(5.5f, 7f, 1.2f, 2.4f));
        Window(g, nw, sw, 2f, 3.5f, 1.2f, 2.4f, mIron);
        Window(g, nw, sw, 5.5f, 7f, 1.2f, 2.4f, mIron);
        MakeDoor(g, new Vector3(58f, y0, 189f), Vector3.right, 1.0f, 2.6f, mWoodDark, null, "", new Vector3(59f, y0, 191f));
        MakeDoor(g, new Vector3(60f, y0, 189f), Vector3.left, 1.0f, 2.6f, mWoodDark, null, "", new Vector3(59f, y0, 191f));
        MakeDoor(g, new Vector3(63f, y0, 199f), Vector3.left, 2.0f, 2.6f, mWoodDark, null, "", new Vector3(62f, y0, 196f));
        Wall(g, new Vector3(66f, y0, 189f), new Vector3(66f, y0, 199f), wh, 0.2f, mWoodDark, new Op(4f, 5.2f, 0f, 2.2f));
        MakeDoor(g, new Vector3(66f, y0, 193f), Vector3.forward, 1.2f, 2.2f, mWoodMid, null, "", new Vector3(68f, y0, 193.6f));
        var floor = Box(g, new Vector3(60f, y0 + 0.05f, 194f), new Vector3(16f, 0.1f, 10f), mStoneDark, true); Tag(floor, "stone"); ArchFloor(floor);
        MeshObj(g, MeshKit.Gable(10.8f, 1.4f, 16.9f), new Vector3(62f, y0 + wh, 194f), Quaternion.Euler(0f, 90f, 0f), Vector3.one, mRoof, true); ArchRoof(g, 10.8f, 1.4f, 16.9f, new Vector3(62f, y0 + wh, 194f), Quaternion.Euler(0f, 90f, 0f));

        Box(g, new Vector3(59f, y0 + 0.5f, 194f), new Vector3(9f, 0.9f, 0.9f), mIron, true);
        Box(g, new Vector3(59f, y0 + 0.97f, 194f), new Vector3(9f, 0.04f, 0.8f), mBlack, false);
        var cans = Grp("Cans", g);
        for (int i = 0; i < 24; i++)
            Cyl(cans, new Vector3(55.2f + i * 0.34f, y0 + 1.05f, 194f + ((i % 3) - 1) * 0.12f), 0.06f, 0.11f, mTin);
        var cs = cans.gameObject.AddComponent<UnseenShift>();
        cs.moveBy = new Vector3(0.9f, 0f, 0f); cs.radius = 12f; cs.minDelay = 3f; cs.sound = "click"; cs.duration = 2f;
        var boiler = Cyl(g, new Vector3(55.6f, y0 + 1.4f, 196.6f), 1.0f, 2.6f, mRust, true); Tag(boiler, "stone");
        Cyl(g, new Vector3(55.6f, y0 + 3.0f, 196.6f), 0.18f, 1.2f, mIron);
        Box(g, new Vector3(63.5f, y0 + 0.5f, 191f), new Vector3(2.2f, 0.9f, 0.8f), mWoodMid, true);
        MakeNote(g, "cannery2", new Vector3(63.5f, y0 + 0.97f, 191f), 10f);
        Box(g, new Vector3(55f, y0 + 0.5f, 190.2f), new Vector3(1.0f, 1.0f, 1.0f), mWoodPale, true);
        Box(g, new Vector3(55.2f, y0 + 1.4f, 190.1f), new Vector3(0.8f, 0.8f, 0.8f), mWoodMid, true);
        Box(g, new Vector3(64.8f, y0 + 0.4f, 197.4f), new Vector3(1.2f, 0.8f, 0.9f), mWoodMid, true);
        for (int i = 0; i < 6; i++) HangLamp(g, new Vector3(55.5f + i * 1.7f, y0 + wh - 0.1f, 194f), 1.0f);
        MakeFlask(g, new Vector3(54.7f, y0 + 0.1f, 191.6f));

        Box(g, new Vector3(68.4f, y0 + 0.4f, 190.6f), new Vector3(1.6f, 0.8f, 0.7f), mWoodDark, true);
        MakeNote(g, "cannery1", new Vector3(68.4f, y0 + 0.84f, 190.6f), -15f);
        Box(g, new Vector3(69.65f, y0 + 0.6f, 197.2f), new Vector3(0.1f, 1.2f, 0.8f), mIron, true);
        Box(g, new Vector3(69.2f, y0 + 1.15f, 197.2f), new Vector3(1.0f, 0.1f, 0.8f), mIron, true);
        Box(g, new Vector3(69.2f, y0 + 0.05f, 197.2f), new Vector3(1.0f, 0.1f, 0.8f), mIron, true);
        Box(g, new Vector3(69.2f, y0 + 0.6f, 196.84f), new Vector3(1.0f, 1.2f, 0.08f), mIron, true);
        Box(g, new Vector3(69.2f, y0 + 0.6f, 197.56f), new Vector3(1.0f, 1.2f, 0.08f), mIron, true);
        var sdoor = Box(g, new Vector3(68.68f, y0 + 0.6f, 197.2f), new Vector3(0.06f, 1.1f, 0.74f), mIron, true);
        var sdial = DialLock.Build(g, new Vector3(68.62f, y0 + 0.7f, 197.2f), 90f, new[] { 6, 0, 5 });
        var wt = MakePickup(g, "weight", new Vector3(69.15f, y0 + 0.1f, 197.2f), 0f);
        wt.gameObject.SetActive(false);
        sdial.onOpen = () =>
        {
            sdoor.SetActive(false);
            wt.gameObject.SetActive(true);
            AudioDirector.Play("creak", sdoor.transform.position, 0.8f, 0.7f, 30f);
        };
        Wicker(g, new Vector3(69.2f, y0, 190.1f), 180f, 1f);

        Boardwalk(g, vis, new Vector3(62f, 0f, 199.6f), new Vector3(62f, 0f, 214f), 2.4f, 1.75f);
        MakeLampPost(g, new Vector3(60.5f, 1.8f, 212f), true, new Vector3(62f, 1.85f, 210f), 180f);
        Wicker(g, new Vector3(62.8f, 1.8f, 213.5f), 0f, 1f);
        MakeBoat(g, new Vector3(65.4f, -0.28f, 207f), 10f, 3f);
        MakeFlask(g, new Vector3(63.4f, 1.9f, 205f));
        StaticBatchingUtility.Combine(vis.gameObject);

        AddZone("cannery", new Vector3(60f, y0 + 1.7f, 194f), new Vector3(16f, 3.4f, 10f), 0.3f, Thought("The line is still running. Nothing is on it, and it is still running."), null, true);
        AddZone("pier", new Vector3(62f, 3f, 207f), new Vector3(4f, 6f, 16f), 0.25f, Thought("Past the end of the pier, something is standing very still."), null, true);
    }
}
