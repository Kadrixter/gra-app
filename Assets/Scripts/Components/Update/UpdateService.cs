using System;
using System.Collections;
using System.IO;
using UnityEngine;
using UnityEngine.Networking;

namespace Hopka
{
    /* Aktualizacje z GitHub Releases (Kadrixter/gra-app, plik gra.apk) - przeniesione z Project GP.
       Sprawdza 3 s po starcie i z przycisku w menu; pobiera z postępem; instaluje przez
       PackageInstaller (wtyczka HopkaUpdater.androidlib). Pasek rysuje Hud na podstawie Info. */
    sealed class UpdateService : MonoBehaviour
    {
        const string Api = "https://api.github.com/repos/Kadrixter/gra-app/releases/latest";
        const string Page = "https://github.com/Kadrixter/gra-app/releases/latest";
        const string JavaClass = "pl.kadrixter.hopka.UnityUpdater";

        public sealed class View { public string Text, Button; public float Progress = -1; }
        public static View Info { get; private set; }

        enum St { Idle, Available, Permission, Downloading, Installing, Failed }
        static UpdateService inst;
        St st;
        string latest, url, failMsg;
        long size;
        bool checking;
        UnityWebRequest req;

        public static void Create() { if (!inst) inst = new GameObject("UpdateService").AddComponent<UpdateService>(); }

        IEnumerator Start() { yield return new WaitForSecondsRealtime(3); yield return Check(null); }

        public static void CheckNow(Action<string> report) { if (inst && !inst.checking) inst.StartCoroutine(inst.Check(report)); }

        [Serializable] class Asset { public string name; public long size; public string browser_download_url; }
        [Serializable] class Release { public string tag_name; public Asset[] assets; }

        IEnumerator Check(Action<string> report)
        {
            checking = true;
            using var w = UnityWebRequest.Get(Api);
            w.SetRequestHeader("Accept", "application/vnd.github+json");
            w.SetRequestHeader("User-Agent", "Hopka-Unity");
            w.timeout = 15;
            yield return w.SendWebRequest();
            checking = false;
            if (w.result != UnityWebRequest.Result.Success) { report?.Invoke("Nie udało się sprawdzić"); yield break; }
            Release r = null;
            try { r = JsonUtility.FromJson<Release>(w.downloadHandler.text); } catch { }
            Asset apk = null;
            foreach (var a in r?.assets ?? Array.Empty<Asset>()) if (a.name != null && a.name.EndsWith(".apk")) apk = a;
            string v = (r?.tag_name ?? "").TrimStart('v', 'V');
            if (apk == null || !Newer(v, Application.version)) { report?.Invoke("Masz najnowszą wersję :]"); yield break; }
            latest = v; url = apk.browser_download_url; size = apk.size;
            if (st is St.Idle or St.Failed) st = St.Available;
            report?.Invoke("Jest nowa wersja " + v);
        }

        internal static bool Newer(string a, string b)
        {
            int[] x = Parse(a), y = Parse(b);
            for (int i = 0; i < Math.Max(x.Length, y.Length); i++)
            {
                int xi = i < x.Length ? x[i] : 0, yi = i < y.Length ? y[i] : 0;
                if (xi != yi) return xi > yi;
            }
            return false;
        }

        static int[] Parse(string v)
        {
            var parts = (v ?? "").Split('.');
            var o = new int[parts.Length];
            for (int i = 0; i < parts.Length; i++) int.TryParse(parts[i], out o[i]);
            return o;
        }

        public static void Press()
        {
            if (!inst) return;
            switch (inst.st)
            {
                case St.Failed: Application.OpenURL(Page); break;
                case St.Permission: Call("openInstallSettings"); break;
                case St.Available: inst.StartUpdate(); break;
            }
        }

        string ApkPath => Path.Combine(Application.temporaryCachePath, "update.apk");

        void StartUpdate()
        {
            if (Android && !CallBool("canInstall")) { st = St.Permission; Call("openInstallSettings"); return; }
            StartCoroutine(Download());
        }

        void OnApplicationFocus(bool focus)
        {
            if (focus && st == St.Permission && Android && CallBool("canInstall")) StartCoroutine(Download());
        }

        IEnumerator Download()
        {
            st = St.Downloading;
            if (File.Exists(ApkPath)) File.Delete(ApkPath);
            req = new UnityWebRequest(url, UnityWebRequest.kHttpVerbGET) { downloadHandler = new DownloadHandlerFile(ApkPath) { removeFileOnAbort = true } };
            req.SetRequestHeader("User-Agent", "Hopka-Unity");
            yield return req.SendWebRequest();
            bool ok = req.result == UnityWebRequest.Result.Success;
            req.Dispose(); req = null;
            if (!ok) { st = St.Failed; failMsg = "Nie udało się pobrać aktualizacji"; yield break; }
            st = St.Installing;
            if (!Android) { failMsg = "Pobrano (instalacja tylko na Androidzie)"; yield break; }
            Call("install", ApkPath);
        }

        void Update()
        {
            if (st == St.Installing && Android)
            {
                int s = JavaStatic<int>("status");
                if (s == -1) { st = St.Failed; failMsg = "Aktualizacja nieudana: " + JavaStatic<string>("message"); }
                else if (s == -3) failMsg = "Potwierdź instalację w oknie systemu";
            }
            Info = st switch
            {
                St.Available => new View { Text = $"Jest nowa wersja {latest} ({size / 1048576f:0.0} MB)", Button = "Aktualizuj" },
                St.Permission => new View { Text = "Zezwól na instalowanie z tego źródła i wróć", Button = "Ustawienia" },
                St.Downloading => new View
                {
                    Text = $"Pobieram {latest}... {(int)(Prog() * 100)}%",
                    Progress = Prog()
                },
                St.Installing => new View { Text = failMsg ?? $"Instaluję {latest}..." },
                St.Failed => new View { Text = failMsg, Button = "Strona" },
                _ => null
            };
        }

        float Prog() => req != null && size > 0 ? Mathf.Clamp01(req.downloadedBytes / (float)size) : 0;

        // ---------- most do Javy ----------
        static bool Android => Application.platform == RuntimePlatform.Android;

        static AndroidJavaObject Activity()
        {
            using var up = new AndroidJavaClass("com.unity3d.player.UnityPlayer");
            return up.GetStatic<AndroidJavaObject>("currentActivity");
        }

        static bool CallBool(string m)
        {
            try { using var c = new AndroidJavaClass(JavaClass); using var a = Activity(); return c.CallStatic<bool>(m, a); }
            catch (Exception e) { Debug.LogWarning("[Hopka] Updater " + m + ": " + e.Message); return false; }
        }

        static void Call(string m, params object[] args)
        {
            try
            {
                using var c = new AndroidJavaClass(JavaClass); using var a = Activity();
                var all = new object[args.Length + 1]; all[0] = a; Array.Copy(args, 0, all, 1, args.Length);
                c.CallStatic(m, all);
            }
            catch (Exception e) { if (inst) { inst.st = St.Failed; inst.failMsg = "Aktualizacja nieudana: " + e.Message; } }
        }

        static T JavaStatic<T>(string f) { try { using var c = new AndroidJavaClass(JavaClass); return c.GetStatic<T>(f); } catch { return default; } }
    }
}
