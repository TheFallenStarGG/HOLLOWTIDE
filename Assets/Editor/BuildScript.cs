using System;
using System.IO;
using System.Reflection;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

public static class BuildScript
{
    const string ScenePath = "Assets/Scenes/Main.unity";
    const string UrpPackagePath = "Packages/com.unity.render-pipelines.universal";

    public static void BuildAndroid()
    {
        try
        {
            PrepareAssets();
            ConfigureCommon();
            ConfigureAndroid();
            ApplyIcon(NamedBuildTarget.Android);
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
            if (HasArg("-devBuild")) options.extraScriptingDefines = new[] { "HOLLOWTIDE_DEV" };
            RunBuild(options, apk);
        }
        catch (Exception e)
        {
            Debug.LogException(e);
            EditorApplication.Exit(1);
        }
    }

    public static void BuildWindows()
    {
        try
        {
            PrepareAssets();
            ConfigureCommon();
            ConfigureWindows();
            ApplyIcon(NamedBuildTarget.Standalone);
            KeepFogVariants();

            string outDir = GetArg("-customBuildPath") ?? "build/StandaloneWindows64";
            if (outDir.EndsWith(".exe", StringComparison.OrdinalIgnoreCase))
                outDir = Path.GetDirectoryName(outDir);
            Directory.CreateDirectory(outDir);
            string exe = Path.Combine(outDir, "HOLLOWTIDE.exe");

            var options = new BuildPlayerOptions
            {
                scenes = new[] { ScenePath },
                locationPathName = exe,
                target = BuildTarget.StandaloneWindows64,
                targetGroup = BuildTargetGroup.Standalone,
                options = BuildOptions.None
            };
            RunBuild(options, exe);
        }
        catch (Exception e)
        {
            Debug.LogException(e);
            EditorApplication.Exit(1);
        }
    }

    // A Linux player that renders the trailer on a CI machine. Never published.
    public static void BuildTrailer()
    {
        try
        {
            PrepareAssets();
            ConfigureCommon();
            KeepFogVariants();
            PlayerSettings.SetScriptingBackend(NamedBuildTarget.Standalone, ScriptingImplementation.Mono2x);
            PlayerSettings.SetUseDefaultGraphicsAPIs(BuildTarget.StandaloneLinux64, false);
            PlayerSettings.SetGraphicsAPIs(BuildTarget.StandaloneLinux64, new[] { GraphicsDeviceType.OpenGLCore });
            PlayerSettings.fullScreenMode = FullScreenMode.Windowed;
            PlayerSettings.defaultScreenWidth = 640;
            PlayerSettings.defaultScreenHeight = 360;
            PlayerSettings.runInBackground = true;

            string outDir = "build/Trailer";
            Directory.CreateDirectory(outDir);
            string exe = Path.Combine(outDir, "trailer.x86_64");
            var options = new BuildPlayerOptions
            {
                scenes = new[] { ScenePath },
                locationPathName = exe,
                target = BuildTarget.StandaloneLinux64,
                targetGroup = BuildTargetGroup.Standalone,
                options = BuildOptions.None,
                extraScriptingDefines = new[] { "HOLLOWTIDE_TRAILER" }
            };
            RunBuild(options, exe);
        }
        catch (Exception e)
        {
            Debug.LogException(e);
            EditorApplication.Exit(1);
        }
    }

    public static void BuildCollisionCheck()
    {
        try
        {
            PrepareAssets();
            ConfigureCommon();
            KeepFogVariants();
            PlayerSettings.SetScriptingBackend(NamedBuildTarget.Standalone, ScriptingImplementation.Mono2x);
            PlayerSettings.SetUseDefaultGraphicsAPIs(BuildTarget.StandaloneLinux64, false);
            PlayerSettings.SetGraphicsAPIs(BuildTarget.StandaloneLinux64, new[] { GraphicsDeviceType.OpenGLCore });
            PlayerSettings.fullScreenMode = FullScreenMode.Windowed;
            PlayerSettings.defaultScreenWidth = 320;
            PlayerSettings.defaultScreenHeight = 180;
            PlayerSettings.runInBackground = true;

            string outDir = "build/Check";
            Directory.CreateDirectory(outDir);
            string exe = Path.Combine(outDir, "check.x86_64");
            var options = new BuildPlayerOptions
            {
                scenes = new[] { ScenePath },
                locationPathName = exe,
                target = BuildTarget.StandaloneLinux64,
                targetGroup = BuildTargetGroup.Standalone,
                options = BuildOptions.None,
                extraScriptingDefines = new[] { "HOLLOWTIDE_CHECK" }
            };
            RunBuild(options, exe);
        }
        catch (Exception e)
        {
            Debug.LogException(e);
            EditorApplication.Exit(1);
        }
    }

    static void RunBuild(BuildPlayerOptions options, string output)
    {
        var report = BuildPipeline.BuildPlayer(options);
        if (report.summary.result != UnityEditor.Build.Reporting.BuildResult.Succeeded)
        {
            Debug.LogError("BUILD FAILED: " + report.summary.result + " (" + report.summary.totalErrors + " errors)");
            EditorApplication.Exit(1);
            return;
        }
        Debug.Log("BUILD OK: " + output);
    }

    static bool HasArg(string name)
    {
        return Array.IndexOf(Environment.GetCommandLineArgs(), name) >= 0;
    }

    static string GetArg(string name)
    {
        var args = Environment.GetCommandLineArgs();
        for (int i = 0; i < args.Length - 1; i++)
            if (args[i] == name) return args[i + 1];
        return null;
    }

    static string ReadVersion()
    {
        try
        {
            string root = Directory.GetParent(Application.dataPath).FullName;
            string path = Path.Combine(root, "version.txt");
            if (File.Exists(path))
            {
                string v = File.ReadAllText(path).Trim();
                if (v.StartsWith("v") || v.StartsWith("V")) v = v.Substring(1);
                var parts = v.Split('.');
                int a, b, c;
                if (parts.Length == 3 && int.TryParse(parts[0], out a) && int.TryParse(parts[1], out b) && int.TryParse(parts[2], out c))
                    return a + "." + b + "." + c;
            }
        }
        catch (Exception e)
        {
            Debug.LogWarning("VERSION: could not read version.txt (" + e.Message + ")");
        }
        return "0.1.0";
    }

    static int VersionCode(string version)
    {
        var p = version.Split('.');
        return int.Parse(p[0]) * 10000 + int.Parse(p[1]) * 100 + int.Parse(p[2]);
    }

    static void PrepareAssets()
    {
        Directory.CreateDirectory("Assets/Resources");
        Directory.CreateDirectory("Assets/Scenes");
        Directory.CreateDirectory("Assets/Settings");

        MakeMaterial("Assets/Resources/BaseLit.mat", "Universal Render Pipeline/Lit");
        MakeMaterial("Assets/Resources/BaseUnlit.mat", "Universal Render Pipeline/Unlit");
        MakeMaterial("Assets/Resources/BaseParticle.mat", "Universal Render Pipeline/Particles/Unlit");

        var add = MakeMaterial("Assets/Resources/FxAdd.mat", "Universal Render Pipeline/Unlit");
        MakeTransparent(add, true);
        var alpha = MakeMaterial("Assets/Resources/FxAlpha.mat", "Universal Render Pipeline/Unlit");
        MakeTransparent(alpha, false);

        var beastShader = Shader.Find("Hollow/Beast");
        if (beastShader == null) throw new Exception("Shader not found: Hollow/Beast (HollowBeast.shader is missing or failed to compile)");
        MakeMaterialFromShader("Assets/Resources/HollowBeast.mat", beastShader);
        var beamShader = Shader.Find("Hollow/Beam");
        if (beamShader == null) throw new Exception("Shader not found: Hollow/Beam (HollowBeam.shader is missing or failed to compile)");
        MakeMaterialFromShader("Assets/Resources/HollowBeam.mat", beamShader);
        var hs = Shader.Find("Hollow/Vertex");
        if (hs != null) MakeMaterialFromShader("Assets/Resources/HollowVertex.mat", hs);
        var ts = Shader.Find("Hollow/Terrain");
        if (ts != null) MakeMaterialFromShader("Assets/Resources/HollowTerrain.mat", ts);
        var vms = Shader.Find("Hollow/ViewModel");
        if (vms != null) MakeMaterialFromShader("Assets/Resources/HollowViewModel.mat", vms);
        var vfx = Shader.Find("Hollow/ViewFx");
        if (vfx != null) MakeMaterialFromShader("Assets/Resources/HollowViewFx.mat", vfx);
        var ws = Shader.Find("Hollow/Water");
        if (ws != null) MakeMaterialFromShader("Assets/Resources/HollowWater.mat", ws);
        var fs = Shader.Find("Hollow/Flora");
        if (fs != null) MakeMaterialFromShader("Assets/Resources/HollowFlora.mat", fs);
        else Debug.LogWarning("Shader Hollow/Vertex not found; the game will fall back to URP Lit.");

        var sky = MakeMaterial("Assets/Resources/Sky.mat", "Skybox/Panoramic");
        sky.SetFloat("_Exposure", 1.25f);
        sky.SetFloat("_Mapping", 1f);
        sky.SetFloat("_ImageType", 0f);
        EditorUtility.SetDirty(sky);

        CreateUrpAsset();

        var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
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
            if (strip != null) strip.enumValueIndex = 1;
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

        var so = new SerializedObject(rp);
        SetFloat(so, "m_ShadowDistance", 40f);
        SetInt(so, "m_ShadowCascadeCount", 2);
        SetInt(so, "m_MSAA", 2);
        SetBool(so, "m_SupportsHDR", true);
        SetFloat(so, "m_RenderScale", 1f);
        SetInt(so, "m_MainLightShadowmapResolution", 2048);
        SetBool(so, "m_SoftShadowsSupported", true);
        SetInt(so, "m_AdditionalLightsRenderingMode", 1);
        SetInt(so, "m_AdditionalLightsPerObjectLimit", 4);
        SetBool(so, "m_AdditionalLightShadowsSupported", true);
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

    static void ApplyIcon(NamedBuildTarget target)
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

            int[] sizes = PlayerSettings.GetIconSizes(target, IconKind.Application);
            var icons = new Texture2D[sizes.Length];
            for (int i = 0; i < icons.Length; i++) icons[i] = tex;
            PlayerSettings.SetIcons(target, icons, IconKind.Application);
            Debug.Log("ICON: applied " + source + " (" + tex.width + "x" + tex.height + ") to " + icons.Length + " " + target.TargetName + " icon sizes.");
        }
        catch (Exception e)
        {
            Debug.LogWarning("ICON: failed (" + e.Message + "), using Unity's default icon.");
        }
    }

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

    static void ConfigureCommon()
    {
        string version = ReadVersion();
        PlayerSettings.companyName = "TheFallenStar";
        PlayerSettings.productName = "HOLLOWTIDE";
        PlayerSettings.bundleVersion = version;
        PlayerSettings.stripEngineCode = false;
        PlayerSettings.colorSpace = ColorSpace.Linear;
        Debug.Log("VERSION: building " + version);
    }

    static void ConfigureAndroid()
    {
        PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.Android, "com.thefallenstar.hollowtide");
        PlayerSettings.Android.bundleVersionCode = VersionCode(ReadVersion());
        PlayerSettings.Android.forceInternetPermission = true;

        PlayerSettings.SetScriptingBackend(NamedBuildTarget.Android, ScriptingImplementation.IL2CPP);
        PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64;
        PlayerSettings.Android.minSdkVersion = AndroidSdkVersions.AndroidApiLevel24;
        PlayerSettings.Android.targetSdkVersion = AndroidSdkVersions.AndroidApiLevelAuto;
        PlayerSettings.SetManagedStrippingLevel(NamedBuildTarget.Android, ManagedStrippingLevel.Low);

        PlayerSettings.defaultInterfaceOrientation = UIOrientation.AutoRotation;
        PlayerSettings.allowedAutorotateToPortrait = false;
        PlayerSettings.allowedAutorotateToPortraitUpsideDown = false;
        PlayerSettings.allowedAutorotateToLandscapeLeft = true;
        PlayerSettings.allowedAutorotateToLandscapeRight = true;

        EditorUserBuildSettings.buildAppBundle = false;
        EditorUserBuildSettings.androidBuildSystem = AndroidBuildSystem.Gradle;
    }

    static void ConfigureWindows()
    {
        PlayerSettings.SetScriptingBackend(NamedBuildTarget.Standalone, ScriptingImplementation.Mono2x);
        PlayerSettings.SetUseDefaultGraphicsAPIs(BuildTarget.StandaloneWindows64, false);
        PlayerSettings.SetGraphicsAPIs(BuildTarget.StandaloneWindows64, new[] { GraphicsDeviceType.Direct3D11 });

        PlayerSettings.fullScreenMode = FullScreenMode.FullScreenWindow;
        PlayerSettings.defaultScreenWidth = 1920;
        PlayerSettings.defaultScreenHeight = 1080;
        PlayerSettings.resizableWindow = true;
        PlayerSettings.runInBackground = false;
        PlayerSettings.forceSingleInstance = false;

        EditorUserBuildSettings.development = false;
    }
}
