using System;
using System.Collections.Generic;
using UnityEngine;

public class VMModel
{
    public Transform root;
    public Dictionary<string, Transform> nodes = new Dictionary<string, Transform>();
    public List<Renderer> renderers = new List<Renderer>();
}

public static class ViewModelGltf
{
    static float Fl(object o) { return (float)(double)o; }

    static int OptInt(Dictionary<string, object> d, string k)
    {
        object v;
        return d.TryGetValue(k, out v) && v != null ? (int)(double)v : 0;
    }

    static void ApplyLocal(Transform t, Dictionary<string, object> n)
    {
        object v;
        var pos = Vector3.zero;
        var rot = Quaternion.identity;
        var sc = Vector3.one;
        if (n.TryGetValue("translation", out v))
        {
            var a = GltfDoc.L(v);
            pos = new Vector3(Fl(a[0]), Fl(a[1]), Fl(a[2]));
        }
        if (n.TryGetValue("rotation", out v))
        {
            var a = GltfDoc.L(v);
            rot = new Quaternion(Fl(a[0]), Fl(a[1]), Fl(a[2]), Fl(a[3]));
        }
        if (n.TryGetValue("scale", out v))
        {
            var a = GltfDoc.L(v);
            sc = new Vector3(Fl(a[0]), Fl(a[1]), Fl(a[2]));
        }
        t.localPosition = pos;
        t.localRotation = rot;
        t.localScale = sc;
    }

    static Matrix4x4 ToMatrix(float[] f, int o)
    {
        var m = new Matrix4x4();
        for (int c = 0; c < 4; c++) m.SetColumn(c, new Vector4(f[o + c * 4], f[o + c * 4 + 1], f[o + c * 4 + 2], f[o + c * 4 + 3]));
        return m;
    }

    static Texture2D DecodeImage(GltfDoc doc, int imageIndex)
    {
        var images = GltfDoc.L(doc.root["images"]);
        var img = GltfDoc.D(images[imageIndex]);
        var view = GltfDoc.D(doc.views[GltfDoc.I(img["bufferView"])]);
        int off = doc.bin + OptInt(view, "byteOffset");
        int len = GltfDoc.I(view["byteLength"]);
        var bytes = new byte[len];
        Buffer.BlockCopy(doc.data, off, bytes, 0, len);
        var tex = new Texture2D(2, 2, TextureFormat.RGBA32, true, true);
        if (!tex.LoadImage(bytes, false)) return null;
        tex.wrapMode = TextureWrapMode.Repeat;
        tex.filterMode = FilterMode.Trilinear;
        tex.anisoLevel = 4;
        tex.Apply(true, false);
        return tex;
    }

    static Material[] BuildMaterials(GltfDoc doc, Func<string, Texture2D, Material> factory)
    {
        if (!doc.root.ContainsKey("materials")) return new Material[0];
        var list = GltfDoc.L(doc.root["materials"]);
        var texCache = new Dictionary<int, Texture2D>();
        var result = new Material[list.Count];
        for (int i = 0; i < list.Count; i++)
        {
            var m = GltfDoc.D(list[i]);
            string name = m.ContainsKey("name") ? (string)m["name"] : "mat" + i;
            Texture2D tex = null;
            object pbr;
            if (m.TryGetValue("pbrMetallicRoughness", out pbr))
            {
                var pd = GltfDoc.D(pbr);
                object bt;
                if (pd.TryGetValue("baseColorTexture", out bt))
                {
                    int ti = GltfDoc.I(GltfDoc.D(bt)["index"]);
                    if (!texCache.TryGetValue(ti, out tex))
                    {
                        var texList = GltfDoc.L(doc.root["textures"]);
                        int src = GltfDoc.I(GltfDoc.D(texList[ti])["source"]);
                        tex = DecodeImage(doc, src);
                        texCache[ti] = tex;
                    }
                }
            }
            result[i] = factory(name, tex);
        }
        return result;
    }

    public static VMModel Load(byte[] glb, Transform parent, Func<string, Texture2D, Material> factory)
    {
        var doc = GltfDoc.Parse(glb);
        if (doc == null) return null;
        var model = new VMModel();
        int count = doc.nodes.Count;
        var trs = new Transform[count];
        for (int i = 0; i < count; i++)
        {
            var n = GltfDoc.D(doc.nodes[i]);
            string nm = n.ContainsKey("name") ? (string)n["name"] : "node" + i;
            trs[i] = new GameObject(nm).transform;
            ApplyLocal(trs[i], n);
            model.nodes[nm] = trs[i];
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
        foreach (var r in sceneNodes)
        {
            var t = trs[GltfDoc.I(r)];
            t.SetParent(parent, false);
            if (model.root == null) model.root = t;
        }
        if (model.root == null) return null;

        var mats = BuildMaterials(doc, factory);

        for (int i = 0; i < count; i++)
        {
            var n = GltfDoc.D(doc.nodes[i]);
            if (!n.ContainsKey("mesh")) continue;
            var meshDef = GltfDoc.D(doc.meshes[GltfDoc.I(n["mesh"])]);
            var prims = GltfDoc.L(meshDef["primitives"]);

            var verts = new List<Vector3>();
            var norms = new List<Vector3>();
            var cols = new List<Color>();
            var uv0 = new List<Vector2>();
            var rest = new List<Vector3>();
            var weights = new List<BoneWeight>();
            var subTris = new List<int[]>();
            var subMats = new List<Material>();
            bool skinned = n.ContainsKey("skin");

            foreach (var po in prims)
            {
                var prim = GltfDoc.D(po);
                var at = GltfDoc.D(prim["attributes"]);
                int cp, cn = 0, cc = 0, cu = 0, cj = 0, cw = 0, ci;
                float[] pos = doc.Read(GltfDoc.I(at["POSITION"]), out cp);
                float[] nrm = at.ContainsKey("NORMAL") ? doc.Read(GltfDoc.I(at["NORMAL"]), out cn) : null;
                float[] col = at.ContainsKey("COLOR_0") ? doc.Read(GltfDoc.I(at["COLOR_0"]), out cc) : null;
                float[] uv = at.ContainsKey("TEXCOORD_0") ? doc.Read(GltfDoc.I(at["TEXCOORD_0"]), out cu) : null;
                float[] jnt = at.ContainsKey("JOINTS_0") ? doc.Read(GltfDoc.I(at["JOINTS_0"]), out cj) : null;
                float[] wgt = at.ContainsKey("WEIGHTS_0") ? doc.Read(GltfDoc.I(at["WEIGHTS_0"]), out cw) : null;
                float[] idx = doc.Read(GltfDoc.I(prim["indices"]), out ci);

                int vc = pos.Length / 3;
                int baseIndex = verts.Count;
                for (int k = 0; k < vc; k++)
                {
                    var p = new Vector3(pos[k * 3], pos[k * 3 + 1], pos[k * 3 + 2]);
                    verts.Add(p);
                    rest.Add(p);
                    norms.Add(nrm != null ? new Vector3(nrm[k * 3], nrm[k * 3 + 1], nrm[k * 3 + 2]) : Vector3.up);
                    if (col != null && cc >= 3) cols.Add(new Color(col[k * cc], col[k * cc + 1], col[k * cc + 2], cc == 4 ? col[k * cc + 3] : 1f));
                    else cols.Add(Color.white);
                    if (uv != null && cu >= 2) uv0.Add(new Vector2(uv[k * cu], uv[k * cu + 1]));
                    else uv0.Add(new Vector2(1f, 0f));
                    if (skinned && jnt != null && wgt != null)
                    {
                        var bw = new BoneWeight();
                        bw.boneIndex0 = (int)jnt[k * 4];
                        bw.boneIndex1 = (int)jnt[k * 4 + 1];
                        bw.boneIndex2 = (int)jnt[k * 4 + 2];
                        bw.boneIndex3 = (int)jnt[k * 4 + 3];
                        bw.weight0 = wgt[k * 4];
                        bw.weight1 = wgt[k * 4 + 1];
                        bw.weight2 = wgt[k * 4 + 2];
                        bw.weight3 = wgt[k * 4 + 3];
                        weights.Add(bw);
                    }
                }
                var tri = new int[idx.Length];
                for (int k = 0; k < idx.Length; k++) tri[k] = (int)idx[k] + baseIndex;
                subTris.Add(tri);
                int mi = prim.ContainsKey("material") ? GltfDoc.I(prim["material"]) : -1;
                subMats.Add(mi >= 0 && mi < mats.Length ? mats[mi] : null);
            }

            var mesh = new Mesh();
            mesh.name = trs[i].name;
            if (verts.Count > 65000) mesh.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32;
            mesh.SetVertices(verts);
            mesh.SetNormals(norms);
            mesh.SetColors(cols);
            mesh.SetUVs(0, uv0);
            mesh.SetUVs(1, rest);
            mesh.subMeshCount = subTris.Count;
            for (int s = 0; s < subTris.Count; s++) mesh.SetTriangles(subTris[s], s);
            if (skinned && weights.Count == verts.Count) mesh.boneWeights = weights.ToArray();
            mesh.RecalculateBounds();

            var go = trs[i].gameObject;
            var matArr = subMats.ToArray();
            if (skinned)
            {
                var skin = GltfDoc.D(doc.skins[GltfDoc.I(n["skin"])]);
                var jl = GltfDoc.L(skin["joints"]);
                var bones = new Transform[jl.Count];
                for (int k = 0; k < jl.Count; k++) bones[k] = trs[GltfDoc.I(jl[k])];
                int cm;
                var ibm = doc.Read(GltfDoc.I(skin["inverseBindMatrices"]), out cm);
                var bind = new Matrix4x4[jl.Count];
                for (int k = 0; k < jl.Count; k++) bind[k] = ToMatrix(ibm, k * 16);
                mesh.bindposes = bind;
                var smr = go.AddComponent<SkinnedMeshRenderer>();
                smr.sharedMesh = mesh;
                smr.bones = bones;
                smr.rootBone = skin.ContainsKey("skeleton") ? trs[GltfDoc.I(skin["skeleton"])] : bones[0];
                smr.sharedMaterials = matArr;
                smr.quality = SkinQuality.Bone4;
                smr.updateWhenOffscreen = true;
                smr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                smr.receiveShadows = false;
                model.renderers.Add(smr);
            }
            else
            {
                go.AddComponent<MeshFilter>().sharedMesh = mesh;
                var mr = go.AddComponent<MeshRenderer>();
                mr.sharedMaterials = matArr;
                mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                mr.receiveShadows = false;
                model.renderers.Add(mr);
            }
        }
        return model;
    }
}

public static class ViewModelMats
{
    static Material baseMat, fxMat;
    static bool init, ok, fxOk;

    public const float LanternGain = 0.045f;

    static void Init()
    {
        if (init) return;
        init = true;
        baseMat = Resources.Load<Material>("HollowViewModel");
        if (baseMat == null)
        {
            var sh = Shader.Find("Hollow/ViewModel");
            if (sh != null) baseMat = new Material(sh);
        }
        ok = baseMat != null && baseMat.shader != null && baseMat.shader.isSupported;
        fxMat = Resources.Load<Material>("HollowViewFx");
        if (fxMat == null)
        {
            var sh2 = Shader.Find("Hollow/ViewFx");
            if (sh2 != null) fxMat = new Material(sh2);
        }
        fxOk = fxMat != null && fxMat.shader != null && fxMat.shader.isSupported;
    }

    public static void SetLight(Vector3 pos, Color col, bool on)
    {
        Shader.SetGlobalVector("_VMLightPos", new Vector4(pos.x, pos.y, pos.z, on ? 1f : 0f));
        Shader.SetGlobalVector("_VMLightCol", new Vector4(col.r, col.g, col.b, 0f));
    }

    static Material Solid(string name, Texture2D tex, Color tint, float tiling, float bump, float smooth, float uvMode, float detail)
    {
        var m = new Material(baseMat);
        m.name = "VM_" + name;
        if (tex != null) m.SetTexture("_BaseMap", tex);
        m.SetColor("_Tint", tint);
        m.SetFloat("_Tiling", tiling);
        m.SetFloat("_Bump", bump);
        m.SetFloat("_Smooth", smooth);
        m.SetFloat("_UvMode", uvMode);
        m.SetFloat("_DetailAmt", detail);
        return m;
    }

    public static Material Make(string name, Texture2D tex)
    {
        Init();
        if (name == "Glass" || name == "Flame")
        {
            if (!fxOk) return name == "Flame" ? Surfaces.Glow(new Color(2.2f, 1.1f, 0.35f)) : Surfaces.Alpha(null, new Color(1f, 0.7f, 0.4f, 0.08f));
            var f = new Material(fxMat);
            f.name = "VM_" + name;
            f.SetFloat("_Mode", name == "Flame" ? 1f : 0f);
            f.renderQueue = name == "Flame" ? 3001 : 3000;
            return f;
        }
        if (!ok)
        {
            switch (name)
            {
                case "Skin": return Surfaces.Flat(new Color(0.40f, 0.235f, 0.175f), 0.25f);
                case "Cloth": return Surfaces.Flat(new Color(0.06f, 0.05f, 0.04f), 0.05f);
                case "Lining": return Surfaces.Flat(new Color(0.02f, 0.017f, 0.015f), 0.02f);
                case "Wood": return Surfaces.Flat(new Color(0.2f, 0.1f, 0.05f), 0.3f);
                case "Wick": return Surfaces.Flat(new Color(0.2f, 0.16f, 0.1f), 0.05f);
                case "Brass": return Surfaces.Metal(new Color(0.24f, 0.165f, 0.055f), 0.4f);
                case "Sheet": return Surfaces.Metal(new Color(0.17f, 0.115f, 0.05f), 0.4f);
                default: return Surfaces.Metal(new Color(0.06f, 0.064f, 0.07f), 0.4f);
            }
        }
        switch (name)
        {
            case "Skin":
            {
                var m = Solid(name, tex, Color.white, 85f, 0.00055f, 0.40f, 0f, 1f);
                m.SetColor("_SssCol", new Color(0.85f, 0.22f, 0.10f, 1f));
                return m;
            }
            case "Cloth": return Solid(name, tex, Color.white, 95f, 0.0011f, 0.10f, 0f, 1f);
            case "Lining": return Solid(name, tex, Color.white, 60f, 0.0004f, 0.05f, 0f, 0.8f);
            case "Wood": return Solid(name, tex, Color.white, 70f, 0.0005f, 0.55f, 0f, 1f);
            case "Wick": return Solid(name, tex, Color.white, 80f, 0.0004f, 0.04f, 0f, 1f);
            case "Brass": return Solid(name, tex, Color.white, 60f, 0.0004f, 0.52f, 1f, 1f);
            case "Sheet": return Solid(name, tex, Color.white, 55f, 0.0004f, 0.45f, 1f, 1f);
            default: return Solid(name, tex, Color.white, 55f, 0.0005f, 0.45f, 1f, 1f);
        }
    }
}
