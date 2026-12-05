#if UNITY_ANDROID
using System.IO;
using UnityEditor.Android;

public class AndroidInstallPermission : IPostGenerateGradleAndroidProject
{
    public int callbackOrder { get { return 0; } }

    public void OnPostGenerateGradleAndroidProject(string path)
    {
        string manifest = Path.Combine(Path.Combine(Path.Combine(path, "src"), "main"), "AndroidManifest.xml");
        if (!File.Exists(manifest)) return;
        string xml = File.ReadAllText(manifest);
        if (xml.Contains("android.permission.REQUEST_INSTALL_PACKAGES")) return;
        string perm = "    <uses-permission android:name=\"android.permission.REQUEST_INSTALL_PACKAGES\" />\n";
        int app = xml.IndexOf("<application");
        if (app >= 0)
        {
            xml = xml.Insert(app, perm);
        }
        else
        {
            int close = xml.LastIndexOf("</manifest>");
            if (close < 0) return;
            xml = xml.Insert(close, perm);
        }
        File.WriteAllText(manifest, xml);
    }
}
#endif
