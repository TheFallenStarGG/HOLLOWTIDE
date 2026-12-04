using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

public static partial class World
{
    static void PointerPost(Transform g, Vector3 pos, float[] yaws)
    {
        Cyl(g, pos + new Vector3(0f, 1.2f, 0f), 0.06f, 2.4f, mWoodDark, true);
        for (int i = 0; i < yaws.Length; i++)
        {
            Quaternion q = Quaternion.Euler(0f, yaws[i], 0f);
            Vector3 fwd = q * Vector3.forward;
            Vector3 c = pos + new Vector3(0f, 2.15f - i * 0.28f, 0f) + fwd * 0.5f;
            Prim(PrimitiveType.Cube, g, c, new Vector3(0.05f, 0.2f, 1.0f), q, mWoodPale, false);
            Prim(PrimitiveType.Cube, g, c + fwd * 0.5f, new Vector3(0.05f, 0.2f, 0.2f), Quaternion.Euler(0f, yaws[i] + 45f, 0f), mWoodPale, false);
        }
    }

    static void Ruin(Transform g, float x0, float z0, float x1, float z1, float y0, float gapAt)
    {
        Vector3 a = new Vector3(x0, y0, z0), b = new Vector3(x1, y0, z0), c = new Vector3(x1, y0, z1), d = new Vector3(x0, y0, z1);
        Wall(g, a, b, Rnd(0.5f, 1.6f), 0.5f, mStoneDark, new Op(gapAt, gapAt + 1.2f, 0f, 3f));
        Wall(g, b, c, Rnd(0.4f, 1.8f), 0.5f, mStoneDark);
        Wall(g, c, d, Rnd(0.5f, 1.4f), 0.5f, mStoneDark);
        Wall(g, d, a, Rnd(0.4f, 1.2f), 0.5f, mStoneDark);
    }

    static void BuildLandmarks()
    {
        var g = Grp("Landmarks", Root);

        float sy = 4.0f;
        float sx = 56f, sz = 81f;
        for (int i = 0; i < 6; i++)
        {
            float s = 1.5f - i * 0.2f;
            BoxR(g, new Vector3(sx + Rnd(-0.1f, 0.1f), sy + 0.18f + i * 0.3f, sz + Rnd(-0.1f, 0.1f)), new Vector3(s, 0.3f, s * 0.8f), Rnd(0f, 90f), i % 2 == 0 ? mStone : mStoneDark, true);
        }
        for (int i = 0; i < 7; i++)
        {
            float a = i * 51f * Mathf.Deg2Rad;
            Cyl(g, new Vector3(sx + Mathf.Sin(a) * 2.2f, sy + 0.12f, sz + Mathf.Cos(a) * 2.2f), 0.03f, 0.24f, mBone);
        }
        Box(g, new Vector3(sx + 1.6f, sy + 0.12f, sz - 1.8f), new Vector3(0.8f, 0.24f, 0.6f), mStone, true);
        MakeNote(g, "shrine", new Vector3(sx + 1.6f, sy + 0.27f, sz - 1.8f), 40f);
        MakeFlask(g, new Vector3(sx - 2.5f, sy + 0.1f, sz + 1.5f));
        MakeLampPost(g, Ground(53.5f, 83.8f), true, Ground(53f, 82.6f, 0.05f), 90f);
        AddZone("shrine", new Vector3(sx, sy + 1.5f, sz), new Vector3(10f, 4f, 10f), 0.15f, Thought("Candles, burned to nothing. Someone was here not long ago."), null, true);

        PointerPost(g, Ground(4.6f, 62.4f), new[] { 0f, 70f, 250f });
        PointerPost(g, Ground(47.6f, 79.2f), new[] { 0f, 90f });
        PointerPost(g, Ground(-60.2f, 56.2f), new[] { 0f, 250f });
        PointerPost(g, Ground(43f, 174.2f), new[] { 270f, 125f });

        MakeLampPost(g, Ground(42f, 140f), true, Ground(41f, 140f, 0.05f), 0f);
        MakeLampPost(g, Ground(10f, 176f), true, Ground(10f, 175f, 0.05f), 0f);
        MakeLampPost(g, Ground(-48f, 140f), true, Ground(-47f, 139f, 0.05f), 0f);

        var orch = Grp("Orchard", g);
        var cells = new Dictionary<int, Transform>();
        float ox = 14f, oz = 134f;
        int placed = 0, tries = 0, seed = 900;
        while (placed < 14 && tries < 400)
        {
            tries++;
            float x = ox + Rnd(-14f, 14f), z = oz + Rnd(-14f, 14f);
            float h = H(x, z);
            if (h < 1.8f || !OpenGround(x, z, 2.5f)) continue;
            float th = Rnd(3.4f, 5f);
            Tree(orch, new Vector3(x, h - 0.1f, z), th, seed++);
            for (int k = 0; k < 3; k++)
                HangLamp(orch, new Vector3(x + Rnd(-1.2f, 1.2f), h + th * Rnd(0.55f, 0.85f), z + Rnd(-1.2f, 1.2f)), Rnd(0.3f, 0.8f));
            placed++;
        }
        Vector3 op = Ground(14f, 120.5f);
        Cyl(g, op + new Vector3(0f, 0.8f, 0f), 0.06f, 1.6f, mWoodDark, true);
        Box(g, op + new Vector3(0f, 1.4f, -0.04f), new Vector3(0.6f, 0.5f, 0.04f), mWoodPale, false);
        WallNote(g, "orchard", op + new Vector3(0f, 1.4f, -0.08f), Vector3.back);
        var late = Glint(g, Ground(14f, 134f, 3.4f), new Color(1f, 0.7f, 0.35f, 0.7f), 0.9f);
        late.SetActive(false);
        AddZone("orchard", new Vector3(ox, 6f, oz), new Vector3(30f, 12f, 30f), 0.25f,
            Thought("The lanterns on the trees are not lit. They are all turned toward you."), () => late.SetActive(true), true);
        MakeFlask(g, Ground(ox + 4f, oz - 9f, 0.02f));

        float vy = 4.0f;
        Ruin(g, -68f, 112f, -61f, 118f, vy, 2f);
        Ruin(g, -58f, 126f, -52f, 131f, vy, 1.5f);
        Ruin(g, -67f, 126f, -62f, 131f, vy, 2.5f);
        Box(g, new Vector3(-61f, vy + 2.25f, 112f), new Vector3(0.9f, 4.5f, 0.9f), mStone, true);
        Box(g, new Vector3(-61f, vy + 0.5f, 113f), new Vector3(1.4f, 0.1f, 0.8f), mStoneDark, false);
        var swing = Grp("Swing", g);
        swing.position = new Vector3(-56f, vy + 2.4f, 118f);
        foreach (var lz in new[] { -1.3f, 1.3f })
            Stick(g, new Vector3(-57.4f, vy, 118f + lz), new Vector3(-56f, vy + 2.5f, 118f + lz * 0.2f), 0.06f, mWoodDark);
        foreach (var lz in new[] { -1.3f, 1.3f })
            Stick(g, new Vector3(-54.6f, vy, 118f + lz), new Vector3(-56f, vy + 2.5f, 118f + lz * 0.2f), 0.06f, mWoodDark);
        Box(g, new Vector3(-56f, vy + 2.5f, 118f), new Vector3(0.12f, 0.12f, 0.3f), mWoodDark, false);
        Cyl(swing, new Vector3(-0.2f, -0.7f, 0f), 0.012f, 1.4f, mRope);
        Cyl(swing, new Vector3(0.2f, -0.7f, 0f), 0.012f, 1.4f, mRope);
        Box(swing, new Vector3(0f, -1.45f, 0f), new Vector3(0.6f, 0.05f, 0.25f), mWoodPale, false);
        var rk = swing.gameObject.AddComponent<Rocker>();
        rk.active = true;
        MakeFlask(g, new Vector3(-58f, vy + 0.1f, 124f));
        MakeLampPost(g, Ground(-57f, 114f), true, Ground(-56f, 113f, 0.05f), 0f);
        AddZone("village", new Vector3(-60f, vy + 2f, 122f), new Vector3(24f, 6f, 24f), 0.2f, Thought("The village stopped here, in the middle of a sentence."), null, true);
    }

    static void BuildAtmosphere()
    {
        var g = Grp("Atmosphere", Root);
        var tfo = new GameObject("TideFigures");
        tfo.transform.SetParent(g, false);
        var tide = tfo.AddComponent<TideFigures>();
        var figs = Grp("Figs", g);
        int placed = 0, tries = 0;
        while (placed < 70 && tries < 14000)
        {
            tries++;
            float x = Rnd(-170f, 170f), z = Rnd(-30f, 250f);
            float h = H(x, z);
            if (h > -1.2f || h < -1.9f) continue;
            bool nearLand = false;
            for (int k = 0; k < 8; k++)
            {
                float a = k * 45f * Mathf.Deg2Rad;
                if (H(x + Mathf.Sin(a) * 12f, z + Mathf.Cos(a) * 12f) > 0.4f) { nearLand = true; break; }
            }
            if (!nearLand) continue;
            Transform head;
            var f = MakeFigure(figs, out head);
            tide.Add(f, head, new Vector3(x, -1.0f, z), 1 + rng.Next(0, 6));
            placed++;
        }

        var lights = Grp("Phantoms", g);
        for (int i = 0; i < 26; i++)
        {
            var pl = Glint(lights, Vector3.zero, new Color(1f, 0.72f, 0.38f, 0.5f), 4.5f);
            Object.DestroyImmediate(pl.GetComponent<Pulse>());
            pl.AddComponent<PhantomLight>();
        }
    }
}
