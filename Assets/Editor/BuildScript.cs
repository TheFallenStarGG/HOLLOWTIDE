using System;
using System.IO;
using System.Reflection;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

// Called by GameCI (buildMethod: BuildScript.BuildAndroid).
// Everything the project needs that normally comes from clicking in the editor is created here:
// URP pipeline asset, base materials (lit, emissive, additive FX, vertex shader, sky), the (empty) start scene
// and Android player settings. The game itself is built in code at runtime (Bootstrap.cs).
public static class BuildScript
{
    const string ScenePath = "Assets/Scenes/Main.unity";
    const string UrpPackagePath = "Packages/com.unity.render-pipelines.universal";

    public static void BuildAndroid()
    {
        try
        {
            PrepareAssets();
            ConfigurePlayer();
            ApplyIcon();
            ApplySigning();
            KeepFogVariants();

            string outDir = GetArg("-customBuildPath") ?? "build/Android";
            string outName = GetArg("-customBuildName") ?? "game";
            if (outDir.EndsWith(".apk", StringComparison.OrdinalIgnoreCase))
            {
                outName = Path.GetFileNameWithoutExtension(outDir);
                outDir = Path.GetDirectoryName(outDir);
            }
            Directory.CreateDirectory(outDir);
            string apk = Path.Combine(outDir, outName + ".apk");

            var options = new BuildPlayerOptions
            {
                scenes = new[] { ScenePath },
                locationPathName = apk,
                target = BuildTarget.Android,
                targetGroup = BuildTargetGroup.Android,
                options = BuildOptions.None
            };
            var report = BuildPipeline.BuildPlayer(options);
            if (report.summary.result != UnityEditor.Build.Reporting.BuildResult.Succeeded)
            {
                Debug.LogError("BUILD FAILED: " + report.summary.result + " (" + report.summary.totalErrors + " errors)");
                EditorApplication.Exit(1);
                return;
            }
            Debug.Log("BUILD OK: " + apk);
        }
        catch (Exception e)
        {
            Debug.LogException(e);
            EditorApplication.Exit(1);
        }
    }

    static string GetArg(string name)
    {
        var args = Environment.GetCommandLineArgs();
        for (int i = 0; i < args.Length - 1; i++)
            if (args[i] == name) return args[i + 1];
        return null;
    }

    // ------------------------------------------------------------------ assets
    static void PrepareAssets()
    {
        Directory.CreateDirectory("Assets/Resources");
        Directory.CreateDirectory("Assets/Scenes");
        Directory.CreateDirectory("Assets/Settings");

        MakeMaterial("Assets/Resources/BaseLit.mat", "Universal Render Pipeline/Lit");
        MakeMaterial("Assets/Resources/BaseUnlit.mat", "Universal Render Pipeline/Unlit");
        MakeMaterial("Assets/Resources/BaseParticle.mat", "Universal Render Pipeline/Particles/Unlit");

        // additive unlit (light beams, glows, god rays): blend state is stored in the asset so the right variant ships
        var add = MakeMaterial("Assets/Resources/FxAdd.mat", "Universal Render Pipeline/Unlit");
        MakeTransparent(add, true);
        // alpha-blended unlit (decals, fog cards, soft shadows)
        var alpha = MakeMaterial("Assets/Resources/FxAlpha.mat", "Universal Render Pipeline/Unlit");
        MakeTransparent(alpha, false);

        // the project's own surface shader (vertex colour + triplanar detail + bump + lantern shadows)
        var hs = Shader.Find("Hollow/Vertex");
        if (hs != null) MakeMaterialFromShader("Assets/Resources/HollowVertex.mat", hs);
        else Debug.LogWarning("Shader Hollow/Vertex not found; the game will fall back to URP Lit.");

        // night sky: equirectangular panorama that Bootstrap paints (stars, moon, clouds) at runtime
        var sky = MakeMaterial("Assets/Resources/Sky.mat", "Skybox/Panoramic");
        sky.SetFloat("_Exposure", 1.25f);
        sky.SetFloat("_Mapping", 1f);
        sky.SetFloat("_ImageType", 0f);
        EditorUtility.SetDirty(sky);

        CreateUrpAsset();

        var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        // fog must be ON in the saved scene or Unity strips every fog shader variant from the build
        RenderSettings.fog = true;
        RenderSettings.fogMode = FogMode.ExponentialSquared;
        RenderSettings.fogDensity = 0.02f;
        EditorSceneManager.SaveScene(scene, ScenePath);
        EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ScenePath, true) };

        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
    }

    static Material MakeMaterial(string path, string shaderName)
    {
        var sh = Shader.Find(shaderName);
        if (sh == null) throw new Exception("Shader not found: " + shaderName + " (is the URP package installed?)");
        return MakeMaterialFromShader(path, sh);
    }

    static Material MakeMaterialFromShader(string path, Shader sh)
    {
        AssetDatabase.DeleteAsset(path);
        var m = new Material(sh);
        AssetDatabase.CreateAsset(m, path);
        return m;
    }

    static void SetF(Material m, string n, float v) { if (m.HasProperty(n)) m.SetFloat(n, v); }

    static void MakeTransparent(Material m, bool additive)
    {
        SetF(m, "_Surface", 1f);
        SetF(m, "_Blend", additive ? 2f : 0f);
        SetF(m, "_SrcBlend", (float)BlendMode.SrcAlpha);
        SetF(m, "_DstBlend", additive ? (float)BlendMode.One : (float)BlendMode.OneMinusSrcAlpha);
        SetF(m, "_SrcBlendAlpha", (float)BlendMode.One);
        SetF(m, "_DstBlendAlpha", additive ? (float)BlendMode.One : (float)BlendMode.OneMinusSrcAlpha);
        SetF(m, "_ZWrite", 0f);
        SetF(m, "_Cull", 0f);
        m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
        m.renderQueue = (int)RenderQueue.Transparent;
        m.SetOverrideTag("RenderType", "Transparent");
        m.SetShaderPassEnabled("ShadowCaster", false);
        EditorUtility.SetDirty(m);
    }

    // Unity strips fog shader variants that no scene uses. The scene is saved with exp2 fog above; this also pins it
    // in Graphics Settings (through reflection because the asset has no public API). Failure here is harmless.
    static void KeepFogVariants()
    {
        try
        {
            var mi = typeof(GraphicsSettings).GetMethod("GetGraphicsSettings", BindingFlags.Static | BindingFlags.NonPublic);
            if (mi == null) return;
            var gs = mi.Invoke(null, null) as UnityEngine.Object;
            if (gs == null) return;
            var so = new SerializedObject(gs);
            var strip = so.FindProperty("m_FogStripping");
            if (strip != null) strip.enumValueIndex = 1;       // Custom
            var p = so.FindProperty("m_FogKeepLinear"); if (p != null) p.boolValue = false;
            p = so.FindProperty("m_FogKeepExp"); if (p != null) p.boolValue = false;
            p = so.FindProperty("m_FogKeepExp2"); if (p != null) p.boolValue = true;
            so.ApplyModifiedPropertiesWithoutUndo();
        }
        catch (Exception e) { Debug.LogWarning("KeepFogVariants skipped: " + e.Message); }
    }

    static void CreateUrpAsset()
    {
        const string rendererPath = "Assets/Settings/URP_Renderer.asset";
        const string assetPath = "Assets/Settings/URP.asset";
        AssetDatabase.DeleteAsset(rendererPath);
        AssetDatabase.DeleteAsset(assetPath);

        ScriptableRendererData rd = null;

        // 1) the same internal helper the "Create > URP Asset (with Universal Renderer)" menu uses
        try
        {
            var asm = typeof(UniversalRenderPipelineAsset).Assembly;
            var rtType = asm.GetType("UnityEngine.Rendering.Universal.RendererType");
            var mi = typeof(UniversalRenderPipelineAsset).GetMethod("CreateRendererAsset",
                BindingFlags.NonPublic | BindingFlags.Public | BindingFlags.Static);
            if (rtType != null && mi != null)
            {
                object[] args = { rendererPath, Enum.ToObject(rtType, 1), false, "Renderer" };
                rd = mi.Invoke(null, args) as ScriptableRendererData;
            }
        }
        catch (Exception e) { Debug.LogWarning("CreateRendererAsset reflection failed: " + e.Message); }

        // 2) fallback: create it by hand and let ResourceReloader fill in shaders / post-process data
        if (rd == null)
        {
            Debug.LogWarning("Falling back to manual UniversalRendererData creation.");
            var data = ScriptableObject.CreateInstance<UniversalRendererData>();
            var ppd = AssetDatabase.LoadAssetAtPath<PostProcessData>(UrpPackagePath + "/Runtime/Data/PostProcessData.asset");
            if (ppd != null) data.postProcessData = ppd;
            AssetDatabase.CreateAsset(data, rendererPath);
            ReloadResources(data);
            rd = data;
        }
        EditorUtility.SetDirty(rd);

        var rp = UniversalRenderPipelineAsset.Create(rd);
        AssetDatabase.CreateAsset(rp, assetPath);

        // tuned for phones; set through SerializedObject so a renamed field only skips that line
        var so = new SerializedObject(rp);
        SetFloat(so, "m_ShadowDistance", 40f);
        SetInt(so, "m_ShadowCascadeCount", 2);
        SetInt(so, "m_MSAA", 2);
        SetBool(so, "m_SupportsHDR", true);
        SetFloat(so, "m_RenderScale", 1f);
        SetInt(so, "m_MainLightShadowmapResolution", 2048);
        SetBool(so, "m_SoftShadowsSupported", true);
        SetInt(so, "m_AdditionalLightsRenderingMode", 1);        // per-pixel extra lights (lamps, candles, lantern)
        SetInt(so, "m_AdditionalLightsPerObjectLimit", 4);
        SetBool(so, "m_AdditionalLightShadowsSupported", true);   // the player's lantern casts real shadows
        SetInt(so, "m_AdditionalLightsShadowmapResolution", 1024);
        so.ApplyModifiedPropertiesWithoutUndo();
        EditorUtility.SetDirty(rp);
        AssetDatabase.SaveAssets();

        GraphicsSettings.defaultRenderPipeline = rp;
        for (int i = 0; i < QualitySettings.names.Length; i++)
        {
            QualitySettings.SetQualityLevel(i, false);
            QualitySettings.renderPipeline = rp;
        }
        AssetDatabase.SaveAssets();
    }

    static void ReloadResources(object obj)
    {
        var t = Type.GetType("UnityEditor.Rendering.ResourceReloader, Unity.RenderPipelines.Core.Editor");
        MethodInfo m = t == null ? null : t.GetMethod("ReloadAllNullIn", BindingFlags.Public | BindingFlags.Static, null, new[] { typeof(object), typeof(string) }, null);
        if (m != null) m.Invoke(null, new object[] { obj, UrpPackagePath });
        else Debug.LogWarning("ResourceReloader not found; URP renderer resources may be missing.");
    }

    static void SetFloat(SerializedObject so, string n, float v) { var p = so.FindProperty(n); if (p != null) p.floatValue = v; else Debug.LogWarning("URP field missing: " + n); }
    static void SetInt(SerializedObject so, string n, int v) { var p = so.FindProperty(n); if (p != null) p.intValue = v; else Debug.LogWarning("URP field missing: " + n); }
    static void SetBool(SerializedObject so, string n, bool v) { var p = so.FindProperty(n); if (p != null) p.boolValue = v; else Debug.LogWarning("URP field missing: " + n); }

    // ------------------------------------------------------------------ app icon
    // Upload a square PNG named icon.png (any capitalisation) to the repo root and it becomes the app icon.
    // No icon.png, or any problem with it, just means Unity's default icon is used; this never fails the build.
    static void ApplyIcon()
    {
        try
        {
            string source = null;
            foreach (var f in Directory.GetFiles(".", "*.png", SearchOption.TopDirectoryOnly))
            {
                if (string.Equals(Path.GetFileName(f), "icon.png", StringComparison.OrdinalIgnoreCase)) { source = f; break; }
            }
            if (source == null)
            {
                Debug.Log("ICON: no icon.png in the repo root, using Unity's default icon.");
                return;
            }

            const string dir = "Assets/AppIcon";
            const string dest = dir + "/icon.png";
            Directory.CreateDirectory(dir);
            File.Copy(source, dest, true);
            AssetDatabase.ImportAsset(dest, ImportAssetOptions.ForceUpdate);

            var imp = AssetImporter.GetAtPath(dest) as TextureImporter;
            if (imp == null)
            {
                Debug.LogWarning("ICON: could not import " + dest + ", using Unity's default icon.");
                return;
            }
            imp.textureType = TextureImporterType.Default;
            imp.alphaIsTransparency = true;
            imp.mipmapEnabled = false;
            imp.npotScale = TextureImporterNPOTScale.None;
            imp.isReadable = true;
            imp.maxTextureSize = 2048;
            imp.textureCompression = TextureImporterCompression.Uncompressed;
            imp.SaveAndReimport();

            var tex = AssetDatabase.LoadAssetAtPath<Texture2D>(dest);
            if (tex == null)
            {
                Debug.LogWarning("ICON: could not load " + dest + ", using Unity's default icon.");
                return;
            }
            if (tex.width != tex.height)
                Debug.LogWarning("ICON: icon.png is " + tex.width + "x" + tex.height + ", it should be square or it will be stretched.");
            if (tex.width < 192)
                Debug.LogWarning("ICON: icon.png is only " + tex.width + "px wide, 512x512 or larger looks best.");

            int[] sizes = PlayerSettings.GetIconSizes(NamedBuildTarget.Android, IconKind.Application);
            var icons = new Texture2D[sizes.Length];
            for (int i = 0; i < icons.Length; i++) icons[i] = tex;
            PlayerSettings.SetIcons(NamedBuildTarget.Android, icons, IconKind.Application);
            Debug.Log("ICON: applied " + source + " (" + tex.width + "x" + tex.height + ") to " + icons.Length + " Android icon sizes.");
        }
        catch (Exception e)
        {
            Debug.LogWarning("ICON: failed (" + e.Message + "), using Unity's default icon.");
        }
    }

    // ------------------------------------------------------------------ signing
    // Same scheme as HAIRTRIGGER: the workflow's "Prepare signing" step writes the password from the
    // ANDROID_KEYSTORE_PASSWORD secret to signing/keystore-pass.txt, this reads it, and the workflow deletes it afterwards.
    // game-ci's androidKeystore* inputs are ignored when a custom buildMethod is used, which is why they are not used.
    static void ApplySigning()
    {
        string root = Directory.GetParent(Application.dataPath).FullName;
        string keystore = Path.Combine(root, "signing", "hollowtide.keystore");
        string passFile = Path.Combine(root, "signing", "keystore-pass.txt");

        if (!File.Exists(keystore))
        {
            Debug.LogWarning("SIGNING: signing/hollowtide.keystore not found, so this APK is signed with a temporary debug key and the next update will need an uninstall first.");
            return;
        }
        if (!File.Exists(passFile))
            throw new Exception("SIGNING: keystore found but signing/keystore-pass.txt is missing. The 'Prepare signing' workflow step must run before the build.");

        string pass = File.ReadAllText(passFile).Trim();
        if (pass.Length == 0)
            throw new Exception("SIGNING: signing/keystore-pass.txt is empty. Check the ANDROID_KEYSTORE_PASSWORD secret.");

        PlayerSettings.Android.useCustomKeystore = true;
        PlayerSettings.Android.keystoreName = keystore;
        PlayerSettings.Android.keystorePass = pass;
        PlayerSettings.Android.keyaliasName = "hollowtide";
        PlayerSettings.Android.keyaliasPass = pass;
        Debug.Log("SIGNING: using " + keystore + " (alias hollowtide).");
    }

    // ------------------------------------------------------------------ player settings
    static void ConfigurePlayer()
    {
        PlayerSettings.companyName = "TheFallenStar";
        PlayerSettings.productName = "HOLLOWTIDE";
        PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.Android, "com.thefallenstar.hollowtide");
        PlayerSettings.bundleVersion = "0.1.0";

        PlayerSettings.SetScriptingBackend(NamedBuildTarget.Android, ScriptingImplementation.IL2CPP);
        PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64;
        PlayerSettings.Android.minSdkVersion = AndroidSdkVersions.AndroidApiLevel24;
        PlayerSettings.Android.targetSdkVersion = AndroidSdkVersions.AndroidApiLevelAuto;
        PlayerSettings.SetManagedStrippingLevel(NamedBuildTarget.Android, ManagedStrippingLevel.Low);

        // the whole game is built from code, so the stripper can't tell which engine components are used
        PlayerSettings.stripEngineCode = false;

        PlayerSettings.colorSpace = ColorSpace.Linear;
        PlayerSettings.defaultInterfaceOrientation = UIOrientation.AutoRotation;
        PlayerSettings.allowedAutorotateToPortrait = false;
        PlayerSettings.allowedAutorotateToPortraitUpsideDown = false;
        PlayerSettings.allowedAutorotateToLandscapeLeft = true;
        PlayerSettings.allowedAutorotateToLandscapeRight = true;

        EditorUserBuildSettings.buildAppBundle = false;
        EditorUserBuildSettings.androidBuildSystem = AndroidBuildSystem.Gradle;
    }
}
