using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

public static partial class World
{
    static void Handprint(Transform p, Vector3 lp, float yaw, float roll)
    {
        var h = Grp("Hand", p);
        h.localPosition = lp;
        h.localRotation = Quaternion.Euler(0f, yaw, roll);
        Box(h, new Vector3(0f, 0f, 0f), new Vector3(0.12f, 0.14f, 0.02f), mGlowPaint, false);
        float[] fx = { -0.045f, -0.015f, 0.015f, 0.045f };
        float[] fl = { 0.09f, 0.115f, 0.105f, 0.08f };
        for (int i = 0; i < 4; i++)
            Box(h, new Vector3(fx[i], 0.07f + fl[i] * 0.5f, 0f), new Vector3(0.022f, fl[i], 0.02f), mGlowPaint, false);
        BoxE(h, new Vector3(-0.09f, 0.03f, 0f), new Vector3(0.1f, 0.025f, 0.02f), new Vector3(0f, 0f, 30f), mGlowPaint, false);
    }

    static void BuildQuarry()
    {
        var g = Grp("Quarry", Root);
        var vis = Grp("Vis", g);
        float y0 = 1.0f, wh = 3.0f, th = 0.4f;
        Vector3 sw = new Vector3(86f, y0, 86f), se = new Vector3(110f, y0, 86f), ne = new Vector3(110f, y0, 96f), nw = new Vector3(86f, y0, 96f);
        Wall(g, sw, se, wh, th, mStone, new Op(11f, 13.2f, 0f, 2.7f));
        Wall(g, se, ne, wh, th, mStone);
        Wall(g, ne, nw, wh, th, mStone);
        Wall(g, nw, sw, wh, th, mStone);
        Wall(g, new Vector3(86f, y0, 90f), new Vector3(110f, y0, 90f), wh, 0.3f, mStone, new Op(3f, 5f, 0f, 2.5f), new Op(19f, 21f, 0f, 2.5f));
        Wall(g, new Vector3(96f, y0, 90f), new Vector3(96f, y0, 96f), wh, 0.3f, mStone);
        Wall(g, new Vector3(100f, y0, 90f), new Vector3(100f, y0, 96f), wh, 0.3f, mStone);
        var floor = Box(g, new Vector3(98f, y0 + 0.05f, 91f), new Vector3(24f, 0.1f, 10f), mStoneDark, true); Tag(floor, "stone"); ArchFloor(floor);
        ArchQuarryRoof(g);
        Box(g, new Vector3(98f, y0 + wh + 0.15f, 91f), new Vector3(25f, 0.3f, 11f), mStoneDark, true);
        for (float bx = 88f; bx <= 108f; bx += 4f) Box(vis, new Vector3(bx, y0 + wh - 0.15f, 91f), new Vector3(0.25f, 0.25f, 10f), mWoodDark, false);

        MakeDoor(g, new Vector3(97f, y0, 86f), Vector3.right, 2.2f, 2.6f, mIron, "hollowkey", "LOCKED   -   THE HOLLOW", new Vector3(98f, y0, 89f));
        var dw = MakeDoor(g, new Vector3(89f, y0, 90f), Vector3.right, 1.9f, 2.5f, mWoodDark, null, "", new Vector3(90f, y0, 93f));
        var dcw = dw.gameObject.AddComponent<DoorCloser>(); dcw.door = dw; dcw.delay = 7f;
        MakeDoor(g, new Vector3(105f, y0, 90f), Vector3.right, 1.9f, 2.5f, mWoodDark, null, "", new Vector3(106f, y0, 93f));

        for (float sx = 86.5f; sx < 110f; sx += 0.8f) Box(vis, new Vector3(sx, y0 + 0.11f, 87.8f), new Vector3(0.12f, 0.06f, 1.5f), mWoodDark, false);
        Box(vis, new Vector3(98f, y0 + 0.17f, 87.2f), new Vector3(23f, 0.05f, 0.07f), mIron, false);
        Box(vis, new Vector3(98f, y0 + 0.17f, 88.4f), new Vector3(23f, 0.05f, 0.07f), mIron, false);
        var cart = Grp("Cart", g);
        cart.position = new Vector3(92f, y0, 87.8f);
        Box(cart, new Vector3(0f, 0.6f, 0f), new Vector3(1.6f, 0.7f, 1.0f), mRust, true);
        foreach (var wx in new[] { -0.55f, 0.55f }) foreach (var wz in new[] { -0.45f, 0.45f })
        {
            var wheel = Cyl(cart, new Vector3(wx, 0.22f, wz * 1.3f), 0.2f, 0.06f, mIron);
            wheel.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
        }
        Box(g, new Vector3(107.5f, y0 + 0.5f, 88f), new Vector3(1.2f, 1.0f, 1.2f), mWoodMid, true);
        Box(g, new Vector3(107.7f, y0 + 1.4f, 88.1f), new Vector3(0.9f, 0.8f, 0.9f), mWoodPale, true);
        MakeFlask(g, new Vector3(88f, y0 + 0.1f, 87f));
        for (int i = 0; i < 3; i++) HangLamp(g, new Vector3(92f + i * 6f, y0 + wh - 0.1f, 88f), 0.8f);

        var glow = new GameObject("GlowPaint");
        glow.transform.SetParent(g, false);
        glow.transform.position = new Vector3(91f, y0 + 1.7f, 95.78f);
        int[] digits = { 3, 8, 1 };
        for (int i = 0; i < 3; i++)
        {
            var sd = SegDisplay.Create(glow.transform, new Vector3((i - 1) * 1.6f, 0f, 0f), 0.75f, mGlowPaint);
            sd.Show(digits[i]);
        }
        float[] hz = { 91.6f, 92.6f, 93.6f, 94.6f, 95.2f, 91.0f };
        float[] hy = { 1.5f, 1.2f, 1.6f, 1.3f, 1.0f, 1.0f };
        for (int i = 0; i < hz.Length; i++)
            Handprint(glow.transform, new Vector3(-4.78f, hy[i] - 1.7f, hz[i] - 95.78f), 90f, (i % 3 - 1) * 14f);
        float[] nx = { 87.6f, 88.6f, 93.8f, 94.7f, 89.4f, 93.1f };
        float[] ny = { 1.2f, 1.9f, 1.3f, 2.0f, 0.9f, 0.7f };
        for (int i = 0; i < nx.Length; i++)
            Handprint(glow.transform, new Vector3(nx[i] - 91f, ny[i] - 1.7f, 0f), 0f, (i % 3 - 1) * 18f);
        var gr = glow.AddComponent<GlowReveal>();
        gr.radius = 12f; gr.noteId = "hollow2"; gr.watchPoint = new Vector3(91f, y0 + 1.7f, 95.55f);
        gr.Collect();
        Wicker(g, new Vector3(86.9f, y0, 90.9f), 270f, 1f);
        Box(g, new Vector3(94.8f, y0 + 0.3f, 94.6f), new Vector3(1.2f, 0.6f, 1.0f), mWoodDark, true);
        MakeFlask(g, new Vector3(87.2f, y0 + 0.1f, 95.2f));

        var pedestal = Box(g, new Vector3(105f, y0 + 0.45f, 93.5f), new Vector3(1.0f, 0.9f, 1.0f), mStone, true); Tag(pedestal, "stone");
        var caseMat = Surfaces.Alpha(null, new Color(0.6f, 0.8f, 0.9f, 0.2f));
        var glassCase = Box(g, new Vector3(105f, y0 + 1.17f, 93.5f), new Vector3(0.8f, 0.55f, 0.8f), caseMat, true);
        NoShadow(glassCase);
        var lensItem = MakePickup(g, "lens", new Vector3(105f, y0 + 0.92f, 93.5f), 0f);
        lensItem.gameObject.SetActive(false);
        var ldial = DialLock.Build(g, new Vector3(105f, y0 + 0.5f, 92.98f), 0f, new[] { 3, 8, 1 });
        ldial.onOpen = () =>
        {
            glassCase.SetActive(false);
            lensItem.gameObject.SetActive(true);
            AudioDirector.Play("key", glassCase.transform.position, 0.9f);
        };
        WallNote(g, "lens", new Vector3(108.6f, y0 + 1.5f, 95.78f), Vector3.back);
        MakeFlask(g, new Vector3(101f, y0 + 0.1f, 95.2f));
        HangLamp(g, new Vector3(105f, y0 + wh - 0.1f, 92f), 0.7f);

        for (float rz = 66f; rz < 86f; rz += 0.8f) Box(vis, new Vector3(98.1f, y0 + 0.08f, rz), new Vector3(1.8f, 0.06f, 0.12f), mWoodDark, false);
        Box(vis, new Vector3(97.4f, y0 + 0.14f, 76f), new Vector3(0.07f, 0.05f, 20f), mIron, false);
        Box(vis, new Vector3(98.8f, y0 + 0.14f, 76f), new Vector3(0.07f, 0.05f, 20f), mIron, false);
        var cart2 = Grp("Cart2", g);
        cart2.position = new Vector3(98.1f, y0, 72f);
        cart2.rotation = Quaternion.Euler(0f, 4f, 0f);
        Box(cart2, new Vector3(0f, 0.6f, 0f), new Vector3(1.0f, 0.7f, 1.6f), mRust, true);
        foreach (var wx in new[] { -0.7f, 0.7f }) foreach (var wz in new[] { -0.55f, 0.55f })
        {
            var wheel = Cyl(cart2, new Vector3(wx * 0.75f, 0.22f, wz), 0.2f, 0.06f, mIron);
            wheel.transform.localRotation = Quaternion.Euler(0f, 0f, 90f);
        }

        Vector3 apex = new Vector3(108f, y0 + 9f, 76f);
        foreach (var lx in new[] { 105.5f, 110.5f }) foreach (var lz in new[] { 73.5f, 78.5f })
            Stick(g, new Vector3(lx, y0, lz), apex, 0.12f, mWoodDark);
        Stick(g, apex, new Vector3(100f, y0 + 7f, 76f), 0.1f, mWoodDark);
        Stick(g, new Vector3(100f, y0 + 7f, 76f), new Vector3(100f, y0 + 3f, 76f), 0.015f, mRope);
        Box(g, new Vector3(100f, y0 + 2.8f, 76f), new Vector3(0.5f, 0.4f, 0.5f), mIron, false);
        Box(g, new Vector3(88f, y0 + 0.5f, 78f), new Vector3(1.8f, 1.0f, 1.2f), mStone, true);
        Box(g, new Vector3(88.2f, y0 + 1.5f, 78.1f), new Vector3(1.6f, 1.0f, 1.1f), mStoneDark, true);
        Box(g, new Vector3(90.5f, y0 + 0.4f, 74f), new Vector3(1.5f, 0.8f, 1.1f), mStone, true);

        Vector3 hs0 = new Vector3(102f, y0, 68f), hs1 = new Vector3(107f, y0, 68f), hs2 = new Vector3(107f, y0, 72f), hs3 = new Vector3(102f, y0, 72f);
        Wall(g, hs0, hs1, 2.4f, 0.2f, mWoodMid, new Op(1.5f, 2.5f, 0f, 2.1f));
        Wall(g, hs1, hs2, 2.4f, 0.2f, mWoodMid, new Op(1.2f, 2.4f, 1.0f, 1.9f));
        Window(g, hs1, hs2, 1.2f, 2.4f, 1.0f, 1.9f, mWoodDark);
        Wall(g, hs2, hs3, 2.4f, 0.2f, mWoodMid);
        Wall(g, hs3, hs0, 2.4f, 0.2f, mWoodMid);
        MakeDoor(g, new Vector3(103.5f, y0, 68f), Vector3.right, 1.0f, 2.1f, mWoodDark, null, "", new Vector3(104f, y0, 70f));
        var sf = Box(g, new Vector3(104.5f, y0 + 0.05f, 70f), new Vector3(5f, 0.1f, 4f), mFloorWood, true); Tag(sf, "wood"); ArchFloor(sf);
        MeshObj(g, MeshKit.Gable(4.8f, 1.0f, 5.9f), new Vector3(104.5f, y0 + 2.4f, 70f), Quaternion.Euler(0f, 90f, 0f), Vector3.one, mRoof, true); ArchRoof(g, 4.8f, 1.0f, 5.9f, new Vector3(104.5f, y0 + 2.4f, 70f), Quaternion.Euler(0f, 90f, 0f));
        Box(g, new Vector3(105.8f, y0 + 0.75f, 71.2f), new Vector3(1.4f, 0.06f, 0.8f), mWoodDark, true);
        foreach (var lx in new[] { 105.2f, 106.4f }) foreach (var lz in new[] { 70.9f, 71.5f })
            Box(g, new Vector3(lx, y0 + 0.4f, lz), new Vector3(0.06f, 0.7f, 0.06f), mWoodDark, false);
        MakeNote(g, "hollow1", new Vector3(105.8f, y0 + 0.8f, 71.2f), 20f);
        Box(g, new Vector3(102.9f, y0 + 0.3f, 71.4f), new Vector3(1.6f, 0.3f, 0.8f), mWoodDark, true);
        Box(g, new Vector3(102.9f, y0 + 0.5f, 71.4f), new Vector3(1.5f, 0.1f, 0.7f), mBlanket, false);
        MakeFlask(g, new Vector3(106.4f, y0 + 0.1f, 68.8f));

        MakeLampPost(g, Ground(84f, 78f), true, Ground(85f, 79f, 0.05f), 90f);
        Wicker(g, Ground(98f, 107f), 180f, 1.2f);
        Wicker(g, Ground(72f, 90f), 90f, 1.1f);
        StaticBatchingUtility.Combine(vis.gameObject);

        AddZone("quarry", new Vector3(98f, y0 + 3f, 80f), new Vector3(38f, 8f, 36f), 0.2f, Thought("The walls are cut too cleanly. Nothing grows in here."), null, true);
        AddZone("darkchamber", new Vector3(91f, y0 + 1.5f, 93f), new Vector3(10f, 3f, 6f), 0.45f, Thought("The dark in here is thick. Something on the walls is almost visible."), null, true);
        AddZone("lenschamber", new Vector3(105f, y0 + 1.5f, 93f), new Vector3(10f, 3f, 6f), 0.3f);
    }
}
