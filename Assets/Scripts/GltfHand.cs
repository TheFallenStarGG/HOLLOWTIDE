using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;
using UnityEngine;

public class GltfHandData
{
    public Transform root;
    public Dictionary<string, Transform> joints = new Dictionary<string, Transform>();
    public List<SkinnedMeshRenderer> renderers = new List<SkinnedMeshRenderer>();
}

public static class MiniJson
{
    public static object Parse(string s)
    {
        int i = 0;
        return Value(s, ref i);
    }

    static void Skip(string s, ref int i)
    {
        while (i < s.Length && char.IsWhiteSpace(s[i])) i++;
    }

    static object Value(string s, ref int i)
    {
        Skip(s, ref i);
        char c = s[i];
        if (c == '{')
        {
            var d = new Dictionary<string, object>();
            i++;
            Skip(s, ref i);
            if (s[i] == '}') { i++; return d; }
            while (true)
            {
                Skip(s, ref i);
                string k = Str(s, ref i);
                Skip(s, ref i);
                i++;
                d[k] = Value(s, ref i);
                Skip(s, ref i);
                if (s[i] == ',') { i++; continue; }
                i++;
                return d;
            }
        }
        if (c == '[')
        {
            var l = new List<object>();
            i++;
            Skip(s, ref i);
            if (s[i] == ']') { i++; return l; }
            while (true)
            {
                l.Add(Value(s, ref i));
                Skip(s, ref i);
                if (s[i] == ',') { i++; continue; }
                i++;
                return l;
            }
        }
        if (c == '"') return Str(s, ref i);
        if (c == 't') { i += 4; return true; }
        if (c == 'f') { i += 5; return false; }
        if (c == 'n') { i += 4; return null; }
        int st = i;
        while (i < s.Length && "+-0123456789.eE".IndexOf(s[i]) >= 0) i++;
        return double.Parse(s.Substring(st, i - st), CultureInfo.InvariantCulture);
    }

    static string Str(string s, ref int i)
    {
        var sb = new StringBuilder();
        i++;
        while (s[i] != '"')
        {
            char c = s[i++];
            if (c == '\\')
            {
                char e = s[i++];
                switch (e)
                {
                    case 'n': sb.Append('\n'); break;
                    case 't': sb.Append('\t'); break;
                    case 'r': sb.Append('\r'); break;
                    case 'b': sb.Append('\b'); break;
                    case 'f': sb.Append('\f'); break;
                    case 'u': sb.Append((char)Convert.ToInt32(s.Substring(i, 4), 16)); i += 4; break;
                    default: sb.Append(e); break;
                }
            }
            else sb.Append(c);
        }
        i++;
        return sb.ToString();
    }
}

class GltfDoc
{
    public byte[] data;
    public int bin;
    public Dictionary<string, object> root;
    public List<object> accessors, views, nodes, meshes, skins;

    public static Dictionary<string, object> D(object o) { return (Dictionary<string, object>)o; }
    public static List<object> L(object o) { return (List<object>)o; }
    public static int I(object o) { return (int)(double)o; }
    public static float F(object o) { return (float)(double)o; }

    static int Opt(Dictionary<string, object> d, string k)
    {
        object v;
        return d.TryGetValue(k, out v) && v != null ? I(v) : 0;
    }

    static int Comps(string t)
    {
        switch (t)
        {
            case "SCALAR": return 1;
            case "VEC2": return 2;
            case "VEC3": return 3;
            case "VEC4": return 4;
            case "MAT2": return 4;
            case "MAT3": return 9;
            case "MAT4": return 16;
        }
        return 1;
    }

    static int CompSize(int ct)
    {
        switch (ct)
        {
            case 5126: case 5125: return 4;
            case 5123: case 5122: return 2;
        }
        return 1;
    }

    float ReadComp(int pos, int ct, bool norm)
    {
        switch (ct)
        {
            case 5126: return BitConverter.ToSingle(data, pos);
            case 5125: return BitConverter.ToUInt32(data, pos);
            case 5123: { float v = BitConverter.ToUInt16(data, pos); return norm ? v / 65535f : v; }
            case 5122: { float v = BitConverter.ToInt16(data, pos); return norm ? Mathf.Max(v / 32767f, -1f) : v; }
            case 5121: { float v = data[pos]; return norm ? v / 255f : v; }
            case 5120: { float v = (sbyte)data[pos]; return norm ? Mathf.Max(v / 127f, -1f) : v; }
        }
        return 0f;
    }

    public float[] Read(int ai, out int comps)
    {
        var a = D(accessors[ai]);
        int count = I(a["count"]);
        int ct = I(a["componentType"]);
        comps = Comps((string)a["type"]);
        bool norm = a.ContainsKey("normalized") && (bool)a["normalized"];
        var r = new float[count * comps];
        if (!a.ContainsKey("bufferView")) return r;
        var v = D(views[I(a["bufferView"])]);
        int baseOff = bin + Opt(v, "byteOffset") + Opt(a, "byteOffset");
        int cs = CompSize(ct);
        int stride = Opt(v, "byteStride");
        if (stride == 0) stride = cs * comps;
        for (int i = 0; i < count; i++)
            for (int c = 0; c < comps; c++)
                r[i * comps + c] = ReadComp(baseOff + i * stride + c * cs, ct, norm);
        return r;
    }

    public static GltfDoc Parse(byte[] glb)
    {
        if (glb == null || glb.Length < 20) return null;
        if (BitConverter.ToUInt32(glb, 0) != 0x46546C67u) return null;
        var doc = new GltfDoc { data = glb, bin = -1 };
        int off = 12;
        string json = null;
        while (off + 8 <= glb.Length)
        {
            int len = (int)BitConverter.ToUInt32(glb, off);
            uint type = BitConverter.ToUInt32(glb, off + 4);
            if (type == 0x4E4F534Au) json = Encoding.UTF8.GetString(glb, off + 8, len);
            else if (type == 0x004E4942u && doc.bin < 0) doc.bin = off + 8;
            off += 8 + len;
        }
        if (json == null || doc.bin < 0) return null;
        doc.root = D(MiniJson.Parse(json));
        doc.accessors = L(doc.root["accessors"]);
        doc.views = L(doc.root["bufferViews"]);
        doc.nodes = L(doc.root["nodes"]);
        doc.meshes = L(doc.root["meshes"]);
        doc.skins = doc.root.ContainsKey("skins") ? L(doc.root["skins"]) : new List<object>();
        return doc;
    }
}

public static class GltfHand
{
    static readonly Matrix4x4 FlipX = Matrix4x4.Scale(new Vector3(-1f, 1f, 1f));

    static readonly string[][] Chains =
    {
        new[] { "wrist", "thumb-metacarpal", "thumb-phalanx-proximal", "thumb-phalanx-distal", "thumb-tip" },
        new[] { "wrist", "index-finger-metacarpal", "index-finger-phalanx-proximal", "index-finger-phalanx-intermediate", "index-finger-phalanx-distal", "index-finger-tip" },
        new[] { "wrist", "middle-finger-metacarpal", "middle-finger-phalanx-proximal", "middle-finger-phalanx-intermediate", "middle-finger-phalanx-distal", "middle-finger-tip" },
        new[] { "wrist", "ring-finger-metacarpal", "ring-finger-phalanx-proximal", "ring-finger-phalanx-intermediate", "ring-finger-phalanx-distal", "ring-finger-tip" },
        new[] { "wrist", "pinky-finger-metacarpal", "pinky-finger-phalanx-proximal", "pinky-finger-phalanx-intermediate", "pinky-finger-phalanx-distal", "pinky-finger-tip" },
    };

    static Matrix4x4 ToMatrix(float[] f, int o)
    {
        var m = new Matrix4x4();
        for (int c = 0; c < 4; c++) m.SetColumn(c, new Vector4(f[o + c * 4], f[o + c * 4 + 1], f[o + c * 4 + 2], f[o + c * 4 + 3]));
        return m;
    }

    static void ApplyLocal(Transform t, Dictionary<string, object> n, bool mirrored)
    {
        object v;
        if (n.TryGetValue("matrix", out v))
        {
            var a = GltfDoc.L(v);
            var f = new float[16];
            for (int i = 0; i < 16; i++) f[i] = GltfDoc.F(a[i]);
            var m = ToMatrix(f, 0);
            if (!mirrored) m = FlipX * m * FlipX;
            Vector3 c0 = m.GetColumn(0), c1 = m.GetColumn(1), c2 = m.GetColumn(2);
            t.localPosition = new Vector3(m.m03, m.m13, m.m23);
            t.localRotation = Quaternion.LookRotation(c2, c1);
            t.localScale = new Vector3(c0.magnitude, c1.magnitude, c2.magnitude);
            return;
        }
        var pos = Vector3.zero;
        var rot = Quaternion.identity;
        var sc = Vector3.one;
        if (n.TryGetValue("translation", out v))
        {
            var a = GltfDoc.L(v);
            pos = new Vector3(GltfDoc.F(a[0]), GltfDoc.F(a[1]), GltfDoc.F(a[2]));
            if (!mirrored) pos.x = -pos.x;
        }
        if (n.TryGetValue("rotation", out v))
        {
            var a = GltfDoc.L(v);
            float x = GltfDoc.F(a[0]), y = GltfDoc.F(a[1]), z = GltfDoc.F(a[2]), w = GltfDoc.F(a[3]);
            rot = mirrored ? new Quaternion(x, y, z, w) : new Quaternion(x, -y, -z, w);
        }
        if (n.TryGetValue("scale", out v))
        {
            var a = GltfDoc.L(v);
            sc = new Vector3(GltfDoc.F(a[0]), GltfDoc.F(a[1]), GltfDoc.F(a[2]));
        }
        t.localPosition = pos;
        t.localRotation = rot;
        t.localScale = sc;
    }

    static Mesh BuildMesh(GltfDoc doc, Dictionary<string, object> prim, string name, bool mirrored)
    {
        var at = GltfDoc.D(prim["attributes"]);
        int cp = 0, cn = 0, cc = 0, cj = 0, cw = 0, ci = 0;
        float[] pos = doc.Read(GltfDoc.I(at["POSITION"]), out cp);
        float[] nrm = null, col = null, jnt = null, wgt = null;
        if (at.ContainsKey("NORMAL")) nrm = doc.Read(GltfDoc.I(at["NORMAL"]), out cn);
        if (at.ContainsKey("COLOR_0")) col = doc.Read(GltfDoc.I(at["COLOR_0"]), out cc);
        if (at.ContainsKey("JOINTS_0")) jnt = doc.Read(GltfDoc.I(at["JOINTS_0"]), out cj);
        if (at.ContainsKey("WEIGHTS_0")) wgt = doc.Read(GltfDoc.I(at["WEIGHTS_0"]), out cw);
        float[] idx = doc.Read(GltfDoc.I(prim["indices"]), out ci);

        int vc = pos.Length / 3;
        float fx = mirrored ? 1f : -1f;
        var verts = new Vector3[vc];
        for (int i = 0; i < vc; i++) verts[i] = new Vector3(fx * pos[i * 3], pos[i * 3 + 1], pos[i * 3 + 2]);

        var mesh = new Mesh();
        mesh.name = name;
        if (vc > 65000) mesh.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32;
        mesh.vertices = verts;

        if (nrm != null)
        {
            var nn = new Vector3[vc];
            for (int i = 0; i < vc; i++) nn[i] = new Vector3(fx * nrm[i * 3], nrm[i * 3 + 1], nrm[i * 3 + 2]);
            mesh.normals = nn;
        }
        var colors = new Color[vc];
        for (int i = 0; i < vc; i++)
        {
            if (col != null && cc >= 3) colors[i] = new Color(col[i * cc], col[i * cc + 1], col[i * cc + 2], cc == 4 ? col[i * cc + 3] : 1f);
            else colors[i] = Color.white;
        }
        mesh.colors = colors;

        if (jnt != null && wgt != null)
        {
            var bw = new BoneWeight[vc];
            for (int i = 0; i < vc; i++)
            {
                bw[i].boneIndex0 = (int)jnt[i * 4];
                bw[i].boneIndex1 = (int)jnt[i * 4 + 1];
                bw[i].boneIndex2 = (int)jnt[i * 4 + 2];
                bw[i].boneIndex3 = (int)jnt[i * 4 + 3];
                bw[i].weight0 = wgt[i * 4];
                bw[i].weight1 = wgt[i * 4 + 1];
                bw[i].weight2 = wgt[i * 4 + 2];
                bw[i].weight3 = wgt[i * 4 + 3];
            }
            mesh.boneWeights = bw;
        }

        var tri = new int[idx.Length];
        for (int i = 0; i + 2 < idx.Length; i += 3)
        {
            tri[i] = (int)idx[i];
            if (mirrored) { tri[i + 1] = (int)idx[i + 1]; tri[i + 2] = (int)idx[i + 2]; }
            else { tri[i + 1] = (int)idx[i + 2]; tri[i + 2] = (int)idx[i + 1]; }
        }
        mesh.triangles = tri;
        mesh.RecalculateBounds();
        return mesh;
    }

    public static GltfHandData Load(byte[] glb, Transform parent, bool mirrored, Material mat)
    {
        var doc = GltfDoc.Parse(glb);
        if (doc == null) return null;

        int count = doc.nodes.Count;
        var trs = new Transform[count];
        for (int i = 0; i < count; i++)
        {
            var n = GltfDoc.D(doc.nodes[i]);
            string nm = n.ContainsKey("name") ? (string)n["name"] : "node" + i;
            trs[i] = new GameObject(nm).transform;
            ApplyLocal(trs[i], n, mirrored);
        }

        for (int i = 0; i < count; i++)
        {
            var n = GltfDoc.D(doc.nodes[i]);
            if (!n.ContainsKey("children")) continue;
            foreach (var c in GltfDoc.L(n["children"])) trs[GltfDoc.I(c)].SetParent(trs[i], false);
        }

        var scenes = GltfDoc.L(doc.root["scenes"]);
        int sceneIdx = doc.root.ContainsKey("scene") ? GltfDoc.I(doc.root["scene"]) : 0;
        var sceneNodes = GltfDoc.L(GltfDoc.D(scenes[sceneIdx])["nodes"]);

        var data = new GltfHandData();
        foreach (var r in sceneNodes)
        {
            var t = trs[GltfDoc.I(r)];
            t.SetParent(parent, false);
            if (data.root == null) data.root = t;
        }
        if (data.root == null) return null;

        for (int i = 0; i < count; i++)
        {
            var n = GltfDoc.D(doc.nodes[i]);
            if (!n.ContainsKey("mesh")) continue;
            var mesh = GltfDoc.D(doc.meshes[GltfDoc.I(n["mesh"])]);
            var prim = GltfDoc.D(GltfDoc.L(mesh["primitives"])[0]);
            var m = BuildMesh(doc, prim, trs[i].name, mirrored);
            var go = trs[i].gameObject;

            if (n.ContainsKey("skin"))
            {
                var skin = GltfDoc.D(doc.skins[GltfDoc.I(n["skin"])]);
                var jl = GltfDoc.L(skin["joints"]);
                var bones = new Transform[jl.Count];
                for (int k = 0; k < jl.Count; k++)
                {
                    bones[k] = trs[GltfDoc.I(jl[k])];
                    data.joints[bones[k].name] = bones[k];
                }
                int cm;
                var ibm = doc.Read(GltfDoc.I(skin["inverseBindMatrices"]), out cm);
                var bind = new Matrix4x4[jl.Count];
                for (int k = 0; k < jl.Count; k++)
                {
                    var bm = ToMatrix(ibm, k * 16);
                    bind[k] = mirrored ? bm : FlipX * bm * FlipX;
                }
                m.bindposes = bind;
                var smr = go.AddComponent<SkinnedMeshRenderer>();
                smr.sharedMesh = m;
                smr.bones = bones;
                smr.rootBone = skin.ContainsKey("skeleton") ? trs[GltfDoc.I(skin["skeleton"])] : bones[0];
                smr.sharedMaterial = mat;
                smr.quality = SkinQuality.Bone4;
                smr.updateWhenOffscreen = true;
                smr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                smr.receiveShadows = false;
                data.renderers.Add(smr);
            }
            else
            {
                go.AddComponent<MeshFilter>().sharedMesh = m;
                var mr = go.AddComponent<MeshRenderer>();
                mr.sharedMaterial = mat;
                mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                mr.receiveShadows = false;
            }
        }

        foreach (var chain in Chains)
        {
            for (int k = 1; k < chain.Length; k++)
            {
                Transform child, par;
                if (data.joints.TryGetValue(chain[k], out child) && data.joints.TryGetValue(chain[k - 1], out par))
                    child.SetParent(par, true);
            }
        }
        return data;
    }
}
