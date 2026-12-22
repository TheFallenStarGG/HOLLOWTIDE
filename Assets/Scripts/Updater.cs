using System;
using System.Collections;
using System.Globalization;
using System.IO;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.Networking;
using UnityEngine.UI;

class UpdateAsset
{
    public string name;
    public string browser_download_url;
    public long size;
}

public static class Updater
{
    const string Releases = "https://github.com/TheFallenStarGG/HOLLOWTIDE/releases";
    static readonly Vector2 Mid = new Vector2(0.5f, 0.5f);

    static GameObject root;
    static Text titleTxt, bodyTxt;
    static RectTransform barFill;
    static GameObject barObj;
    static Button primary, secondary;
    static int choice;
    static string pendingVersion = "";
    static int dlStatus;
    static long dlGot, dlTotal;

    static readonly string WinScript = string.Join("\r\n", new[]
    {
        "param([int]$GamePid,[string]$Zip,[string]$Dir,[string]$Exe)",
        "$ErrorActionPreference = 'Stop'",
        "try { Wait-Process -Id $GamePid -Timeout 60 } catch { }",
        "Start-Sleep -Milliseconds 600",
        "$tmp = Join-Path ([System.IO.Path]::GetTempPath()) ('hollowtide_' + [guid]::NewGuid().ToString('N'))",
        "try {",
        "  Expand-Archive -LiteralPath $Zip -DestinationPath $tmp -Force",
        "  $src = Join-Path $tmp 'HOLLOWTIDE'",
        "  if (-not (Test-Path (Join-Path $src '*.exe'))) { $src = $tmp }",
        "  for ($i = 0; $i -lt 30; $i++) {",
        "    try { Copy-Item -Path (Join-Path $src '*') -Destination $Dir -Recurse -Force; break } catch { Start-Sleep -Milliseconds 500 }",
        "  }",
        "} catch { }",
        "Remove-Item -LiteralPath $tmp -Recurse -Force -ErrorAction SilentlyContinue",
        "Remove-Item -LiteralPath $Zip -Force -ErrorAction SilentlyContinue",
        "Start-Process -FilePath $Exe -WorkingDirectory $Dir"
    });

    static bool Supported
    {
        get { return Application.platform == RuntimePlatform.Android || Application.platform == RuntimePlatform.WindowsPlayer; }
    }

    public static IEnumerator Run()
    {
        if (!Supported) yield break;
        yield return Flow();
        Close();
    }

    static IEnumerator Flow()
    {
        string remote = null, error = null;
        while (true)
        {
            remote = null;
            error = null;
            yield return FetchVersion(v => remote = v, e => error = e);
            if (remote != null) break;
            BuildUi();
            Show("UPDATE CHECK FAILED", "Could not reach GitHub.\n" + error + "\nYou are playing version " + Application.version + ".", "RETRY", "PLAY", false);
            yield return Wait();
            bool retry = choice == 1;
            Close();
            if (!retry) yield break;
        }

        if (!IsNewer(remote, Application.version))
        {
            MenuSystem.I.SetLoading(true, "Version " + Application.version + " is up to date");
            yield return new WaitForSecondsRealtime(1.2f);
            yield break;
        }
        pendingVersion = remote;

        UpdateAsset asset = MakeAsset(remote);
        bool missing = false;
        using (var req = UnityWebRequest.Head(asset.browser_download_url))
        {
            req.timeout = 15;
            yield return req.SendWebRequest();
            if (req.responseCode == 404) missing = true;
            else if (req.result == UnityWebRequest.Result.Success)
                long.TryParse(req.GetResponseHeader("Content-Length"), out asset.size);
        }

        BuildUi();
        if (missing)
        {
            Show("UPDATE NOT READY", "Version " + remote + " is out, but it has no download for this device yet.", "PLAY", null, false);
            yield return Wait();
            yield break;
        }

        string size = asset.size > 0 ? "\nDownload size: " + Mb(asset.size) : "";
        Show("UPDATE AVAILABLE", "Version " + remote + " is out.\nYou are playing version " + Application.version + "." + size + "\n\nUpdate now?", "UPDATE", "NOT NOW", false);
        yield return Wait();
        if (choice != 1) yield break;

        if (Application.platform == RuntimePlatform.Android) yield return AndroidFlow(asset);
        else yield return WindowsFlow(asset);
    }

    static IEnumerator FetchVersion(Action<string> done, Action<string> fail)
    {
        using (var req = UnityWebRequest.Head(Releases + "/latest"))
        {
            req.timeout = 15;
            yield return req.SendWebRequest();
            if (req.result != UnityWebRequest.Result.Success)
            {
                fail(req.error);
                yield break;
            }
            const string marker = "/releases/tag/";
            int at = req.url.IndexOf(marker, StringComparison.Ordinal);
            string v = at < 0 ? "" : CleanTag(req.url.Substring(at + marker.Length));
            if (ParseVersion(v) == null) fail("No release version was found.");
            else done(v);
        }
    }

    static UpdateAsset MakeAsset(string version)
    {
        string name = "HOLLOWTIDEv" + version + (Application.platform == RuntimePlatform.Android ? ".apk" : "-Windows.zip");
        return new UpdateAsset { name = name, browser_download_url = Releases + "/download/v" + version + "/" + name };
    }

    static string CleanTag(string tag)
    {
        if (string.IsNullOrEmpty(tag)) return "";
        tag = tag.Trim();
        if (tag.StartsWith("v") || tag.StartsWith("V")) tag = tag.Substring(1);
        return tag;
    }

    static int[] ParseVersion(string s)
    {
        if (string.IsNullOrEmpty(s)) return null;
        var parts = CleanTag(s).Split('.');
        var v = new int[3];
        for (int i = 0; i < 3; i++)
        {
            int n = 0;
            if (i < parts.Length)
            {
                string p = parts[i];
                int cut = p.IndexOfAny(new[] { '-', '+' });
                if (cut >= 0) p = p.Substring(0, cut);
                if (!int.TryParse(p, out n)) return null;
            }
            v[i] = n;
        }
        return v;
    }

    static bool IsNewer(string remote, string local)
    {
        var r = ParseVersion(remote);
        var l = ParseVersion(local);
        if (r == null || l == null) return false;
        for (int i = 0; i < 3; i++)
            if (r[i] != l[i]) return r[i] > l[i];
        return false;
    }

    static string Mb(long bytes)
    {
        return (bytes / 1048576f).ToString("0.0", CultureInfo.InvariantCulture) + " MB";
    }

    static void BuildUi()
    {
        Close();
        if (UnityEngine.Object.FindObjectOfType<EventSystem>() == null)
            new GameObject("EventSystem", typeof(EventSystem), typeof(StandaloneInputModule));

        root = new GameObject("UpdaterUI");
        var canvas = root.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 1000;
        var cs = root.AddComponent<CanvasScaler>();
        cs.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        cs.referenceResolution = new Vector2(1920f, 1080f);
        cs.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
        cs.matchWidthOrHeight = 0.5f;
        root.AddComponent<GraphicRaycaster>();
        var rt = root.GetComponent<RectTransform>();

        UiKit.Img(UiKit.Stretch("Dim", rt), UiKit.White, new Color(0f, 0f, 0f, 0.94f), false, true);
        var p = UiKit.Panel(rt, "Panel", new Vector2(1100f, 640f));

        var kicker = UiKit.Txt(p, "Kicker", "HOLLOWTIDE", 30, TextAnchor.MiddleCenter, Mid, new Vector2(0f, 250f), new Vector2(900f, 44f), false);
        kicker.color = UiKit.Accent;
        titleTxt = UiKit.Txt(p, "Title", "", 68, TextAnchor.MiddleCenter, Mid, new Vector2(0f, 165f), new Vector2(1000f, 100f), false);
        bodyTxt = UiKit.Txt(p, "Body", "", 34, TextAnchor.UpperCenter, Mid, new Vector2(0f, 10f), new Vector2(900f, 260f), false, true);

        var bar = UiKit.RT("Bar", p, Mid, new Vector2(0f, -120f), new Vector2(800f, 16f));
        UiKit.Img(bar, UiKit.RRect(8), new Color(1f, 1f, 1f, 0.14f), true);
        barFill = UiKit.Stretch("Fill", bar);
        UiKit.Img(barFill, UiKit.RRect(8), UiKit.Accent, true);
        barObj = bar.gameObject;

        primary = UiKit.Btn(p, "UPDATE", Mid, new Vector2(-250f, -230f), new Vector2(440f, 92f), true, () => choice = 1, 36);
        secondary = UiKit.Btn(p, "NOT NOW", Mid, new Vector2(250f, -230f), new Vector2(440f, 92f), false, () => choice = 2, 36);
    }

    static void Show(string title, string body, string primaryLabel, string secondaryLabel, bool bar)
    {
        if (root == null) return;
        titleTxt.text = title;
        bodyTxt.text = body;
        barObj.SetActive(bar);
        if (bar) SetBar(0f);
        bool hp = primaryLabel != null, hs = secondaryLabel != null;
        primary.gameObject.SetActive(hp);
        secondary.gameObject.SetActive(hs);
        if (hp) primary.GetComponentInChildren<Text>().text = primaryLabel;
        if (hs) secondary.GetComponentInChildren<Text>().text = secondaryLabel;
        ((RectTransform)primary.transform).anchoredPosition = new Vector2(hs ? -250f : 0f, -230f);
        ((RectTransform)secondary.transform).anchoredPosition = new Vector2(hp ? 250f : 0f, -230f);
        choice = 0;
    }

    static void SetBar(float p)
    {
        if (barFill == null) return;
        barFill.anchorMax = new Vector2(Mathf.Clamp01(p), 1f);
    }

    static void PollKeys()
    {
        if (root == null) return;
        if (Input.GetKeyDown(KeyCode.Escape) && secondary.gameObject.activeSelf) choice = 2;
        else if ((Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.KeypadEnter)) && primary.gameObject.activeSelf) choice = 1;
    }

    static IEnumerator Wait()
    {
        while (choice == 0)
        {
            PollKeys();
            yield return null;
        }
    }

    static void Close()
    {
        if (root != null) UnityEngine.Object.Destroy(root);
        root = null;
    }

    static IEnumerator WindowsFlow(UpdateAsset asset)
    {
        string zip = Path.Combine(Application.temporaryCachePath, "hollowtide_update.zip");
        while (true)
        {
            Show("DOWNLOADING", "Downloading version " + pendingVersion + "...", null, "CANCEL", true);
            try { if (File.Exists(zip)) File.Delete(zip); } catch (Exception) { }
            bool ok = false;
            using (var req = new UnityWebRequest(asset.browser_download_url, UnityWebRequest.kHttpVerbGET))
            {
                req.downloadHandler = new DownloadHandlerFile(zip) { removeFileOnAbort = true };
                var op = req.SendWebRequest();
                while (!op.isDone)
                {
                    PollKeys();
                    if (choice == 2)
                    {
                        req.Abort();
                        Close();
                        yield break;
                    }
                    long got = (long)req.downloadedBytes;
                    SetBar(req.downloadProgress);
                    bodyTxt.text = "Downloading version " + pendingVersion + "\n" + Mb(got) + (asset.size > 0 ? " of " + Mb(asset.size) : "");
                    yield return null;
                }
                ok = req.result == UnityWebRequest.Result.Success && File.Exists(zip);
            }
            if (ok) break;
            Show("DOWNLOAD FAILED", "Check your connection and try again.", "RETRY", "PLAY CURRENT VERSION", false);
            yield return Wait();
            if (choice != 1) { Close(); yield break; }
        }

        while (true)
        {
            Show("UPDATING", "HOLLOWTIDE will close and reopen by itself when the update is done.", null, null, false);
            yield return new WaitForSecondsRealtime(0.6f);
            if (LaunchWindowsInstaller(zip))
            {
                Application.Quit();
                while (true) yield return null;
            }
            Show("UPDATE FAILED", "Could not start the installer.", "TRY AGAIN", "PLAY CURRENT VERSION", false);
            yield return Wait();
            if (choice != 1) { Close(); yield break; }
        }
    }

    static bool LaunchWindowsInstaller(string zip)
    {
        try
        {
            var proc = System.Diagnostics.Process.GetCurrentProcess();
            string exe = proc.MainModule.FileName;
            string dir = Path.GetDirectoryName(exe);
            string ps1 = Path.Combine(Application.temporaryCachePath, "hollowtide_update.ps1");
            File.WriteAllText(ps1, WinScript);
            string args = "-NoProfile -ExecutionPolicy Bypass -WindowStyle Hidden -File \"" + ps1 + "\" -GamePid " + proc.Id + " -Zip \"" + zip + "\" -Dir \"" + dir + "\" -Exe \"" + exe + "\"";
            var psi = new System.Diagnostics.ProcessStartInfo("powershell.exe", args);
            psi.UseShellExecute = false;
            psi.CreateNoWindow = true;
            System.Diagnostics.Process.Start(psi);
            return true;
        }
        catch (Exception)
        {
            return false;
        }
    }

    static IEnumerator AndroidFlow(UpdateAsset asset)
    {
        long id = -1;
        while (true)
        {
            Show("DOWNLOADING", "Downloading version " + pendingVersion + "...", null, "CANCEL", true);
            bool ok = false;
            id = AndroidEnqueue(asset);
            if (id >= 0)
            {
                float next = 0f;
                while (true)
                {
                    PollKeys();
                    if (choice == 2)
                    {
                        AndroidRemove(id);
                        Close();
                        yield break;
                    }
                    if (Time.unscaledTime >= next)
                    {
                        next = Time.unscaledTime + 0.25f;
                        if (!AndroidPoll(id)) break;
                        if (dlStatus == 8) { ok = true; break; }
                        if (dlStatus == 16) break;
                        SetBar(dlTotal > 0 ? (float)dlGot / dlTotal : 0f);
                        bodyTxt.text = "Downloading version " + pendingVersion + "\n" + Mb(dlGot) + (dlTotal > 0 ? " of " + Mb(dlTotal) : "");
                    }
                    yield return null;
                }
            }
            if (ok) break;
            Show("DOWNLOAD FAILED", "Check your connection and try again.", "RETRY", "PLAY CURRENT VERSION", false);
            yield return Wait();
            if (choice != 1) { Close(); yield break; }
        }

        while (true)
        {
            if (!AndroidCanInstall())
            {
                Show("ALLOW INSTALLS", "Android needs your permission first. Tap OPEN SETTINGS and allow HOLLOWTIDE to install apps.", "OPEN SETTINGS", "PLAY CURRENT VERSION", false);
                yield return Wait();
                if (choice != 1) { Close(); yield break; }
                AndroidOpenInstallSettings();
                Show("ALLOW INSTALLS", "Turn on the permission, come back to the game, then tap CONTINUE.", "CONTINUE", "PLAY CURRENT VERSION", false);
                yield return Wait();
                if (choice != 1) { Close(); yield break; }
                continue;
            }

            bool launched = AndroidLaunchInstaller(id);
            if (launched)
                Show("INSTALLING", "Tap INSTALL on the next screen. If you cancel it, you can try again here or keep playing.", "INSTALL AGAIN", "PLAY CURRENT VERSION", false);
            else
                Show("INSTALL FAILED", "Could not open the installer.", "TRY AGAIN", "PLAY CURRENT VERSION", false);
            yield return Wait();
            if (choice != 1) { Close(); yield break; }
        }
    }

    static AndroidJavaObject Activity()
    {
        using (var up = new AndroidJavaClass("com.unity3d.player.UnityPlayer"))
            return up.GetStatic<AndroidJavaObject>("currentActivity");
    }

    static void Call(AndroidJavaObject o, string method, params object[] args)
    {
        using (o.Call<AndroidJavaObject>(method, args)) { }
    }

    static void AndroidDeleteOldApks(AndroidJavaObject act)
    {
        try
        {
            using (var dir = act.Call<AndroidJavaObject>("getExternalFilesDir", "Download"))
            {
                if (dir == null) return;
                string path = dir.Call<string>("getAbsolutePath");
                if (!Directory.Exists(path)) return;
                foreach (var f in Directory.GetFiles(path, "*.apk"))
                {
                    try { File.Delete(f); } catch (Exception) { }
                }
            }
        }
        catch (Exception) { }
    }

    static long AndroidEnqueue(UpdateAsset asset)
    {
        try
        {
            var act = Activity();
            AndroidDeleteOldApks(act);
            using (var dm = act.Call<AndroidJavaObject>("getSystemService", "download"))
            using (var uriCls = new AndroidJavaClass("android.net.Uri"))
            using (var uri = uriCls.CallStatic<AndroidJavaObject>("parse", asset.browser_download_url))
            using (var req = new AndroidJavaObject("android.app.DownloadManager$Request", uri))
            {
                Call(req, "setTitle", "HOLLOWTIDE update");
                Call(req, "setMimeType", "application/vnd.android.package-archive");
                Call(req, "setNotificationVisibility", 1);
                Call(req, "setDestinationInExternalFilesDir", act, "Download", asset.name);
                return dm.Call<long>("enqueue", req);
            }
        }
        catch (Exception)
        {
            return -1;
        }
    }

    static bool AndroidPoll(long id)
    {
        try
        {
            var act = Activity();
            using (var dm = act.Call<AndroidJavaObject>("getSystemService", "download"))
            using (var q = new AndroidJavaObject("android.app.DownloadManager$Query"))
            {
                Call(q, "setFilterById", new long[] { id });
                using (var c = dm.Call<AndroidJavaObject>("query", q))
                {
                    if (c == null || !c.Call<bool>("moveToFirst")) return false;
                    dlStatus = c.Call<int>("getInt", c.Call<int>("getColumnIndex", "status"));
                    dlGot = c.Call<long>("getLong", c.Call<int>("getColumnIndex", "bytes_so_far"));
                    dlTotal = c.Call<long>("getLong", c.Call<int>("getColumnIndex", "total_size"));
                    c.Call("close");
                    return true;
                }
            }
        }
        catch (Exception)
        {
            return false;
        }
    }

    static void AndroidRemove(long id)
    {
        try
        {
            var act = Activity();
            using (var dm = act.Call<AndroidJavaObject>("getSystemService", "download"))
                dm.Call<int>("remove", new long[] { id });
        }
        catch (Exception) { }
    }

    static bool AndroidCanInstall()
    {
        try
        {
            var act = Activity();
            using (var pm = act.Call<AndroidJavaObject>("getPackageManager"))
                return pm.Call<bool>("canRequestPackageInstalls");
        }
        catch (Exception)
        {
            return true;
        }
    }

    static void AndroidOpenInstallSettings()
    {
        try
        {
            var act = Activity();
            string pkg = act.Call<string>("getPackageName");
            using (var uriCls = new AndroidJavaClass("android.net.Uri"))
            using (var uri = uriCls.CallStatic<AndroidJavaObject>("parse", "package:" + pkg))
            using (var intent = new AndroidJavaObject("android.content.Intent", "android.settings.MANAGE_UNKNOWN_APP_SOURCES", uri))
                act.Call("startActivity", intent);
        }
        catch (Exception) { }
    }

    static bool AndroidLaunchInstaller(long id)
    {
        try
        {
            var act = Activity();
            using (var dm = act.Call<AndroidJavaObject>("getSystemService", "download"))
            using (var uri = dm.Call<AndroidJavaObject>("getUriForDownloadedFile", id))
            using (var intent = new AndroidJavaObject("android.content.Intent", "android.intent.action.VIEW"))
            {
                if (uri == null) return false;
                Call(intent, "setDataAndType", uri, "application/vnd.android.package-archive");
                Call(intent, "addFlags", 1);
                act.Call("startActivity", intent);
                return true;
            }
        }
        catch (Exception)
        {
            return false;
        }
    }
}
