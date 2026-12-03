using UnityEditor;
using UnityEngine;

public class DownloadedAssetImport : AssetPostprocessor
{
    public override uint GetVersion() { return 2; }

    static bool IsDownloaded(string path) { return path.Replace('\\', '/').Contains("/Resources/Downloaded/"); }

    void OnPreprocessTexture()
    {
        if (!IsDownloaded(assetPath)) return;
        var ti = assetImporter as TextureImporter;
        if (ti == null) return;
        string n = System.IO.Path.GetFileNameWithoutExtension(assetPath).ToLowerInvariant();
        bool normal = n.Contains("normal");
        bool data = n.Contains("rough") || n.Contains("displace") || n.Contains("occlusion") || n.Contains("metal") || n.Contains("height");

        ti.textureType = normal ? TextureImporterType.NormalMap : TextureImporterType.Default;
        ti.sRGBTexture = !(normal || data);
        ti.maxTextureSize = 1024;
        ti.mipmapEnabled = true;
        ti.filterMode = FilterMode.Trilinear;
        ti.anisoLevel = 4;
        ti.wrapMode = TextureWrapMode.Repeat;
        ti.textureCompression = TextureImporterCompression.Compressed;
        ti.crunchedCompression = false;
        ti.isReadable = false;
        ti.alphaSource = TextureImporterAlphaSource.None;
    }

    void OnPreprocessModel()
    {
        if (!IsDownloaded(assetPath)) return;
        var mi = assetImporter as ModelImporter;
        if (mi == null) return;
        mi.isReadable = true;
        mi.importCameras = false;
        mi.importLights = false;
        mi.materialImportMode = ModelImporterMaterialImportMode.ImportStandard;
    }
}
