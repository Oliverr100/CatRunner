#if UNITY_EDITOR
using System;
using System.Diagnostics;
using System.IO;
using UnityEditor;
using UnityEngine.Networking;
using Debug = UnityEngine.Debug;

/// <summary>
/// Tools > Polish > Publish to itch.io
/// Pushes the web builds to itch.io with butler, itch.io's official uploader.
/// butler is kept in Library/Butler (Library is not in git). Its login is stored by butler itself
/// in %APPDATA%\itch\butler_creds, so nothing secret is written into the project.
/// Progress is written to Temp/ItchPublish.txt.
/// </summary>
public static class CRItchPublish
{
    const string Menu = "Tools/Polish/Publish to itch.io/";
    const string ButlerUrl = "https://broth.itch.zone/butler/windows-amd64/LATEST/archive/default";
    const string LogPath = "Temp/ItchPublish.txt";
    public const string CatRunnerTarget = "oliverrr100/cat-runner:html5";
    public const string LoneHeroTarget = "oliverrr100/tps-lone-hero:html5";
    public const string ShapeSurvivorTarget = "oliverrr100/shape-survivor:html5";

    static string ButlerDir => Path.GetFullPath("Library/Butler");
    static string ButlerExe => Path.Combine(ButlerDir, "butler.exe");
    static string CatRunnerBuild => Path.GetFullPath("Builds/WebGL-Test");
    static string LoneHeroBuild => Path.GetFullPath("../3D-TPS_LoneHero/Builds/WebGL-Test");
    static string ShapeSurvivorBuild => Path.GetFullPath("../Shape_Survival/FINAL_WEB_BUILD");
    static readonly object gate = new object();

    static void Log(string s)
    {
        lock (gate) File.AppendAllText(LogPath, DateTime.Now.ToString("HH:mm:ss") + "  " + s + "\n");
        Debug.Log("[itch] " + s);
    }

    [MenuItem(Menu + "1  Download butler")]
    public static void DownloadButler()
    {
        Directory.CreateDirectory(ButlerDir);
        string zip = Path.Combine(ButlerDir, "butler.zip");
        var req = UnityWebRequest.Get(ButlerUrl);
        req.downloadHandler = new DownloadHandlerFile(zip);
        var op = req.SendWebRequest();
        Log("downloading butler from " + ButlerUrl);
        EditorApplication.CallbackFunction tick = null;
        tick = () =>
        {
            if (!op.isDone) return;
            EditorApplication.update -= tick;
            bool ok = req.result == UnityWebRequest.Result.Success;
            string err = req.error;
            req.Dispose();
            if (!ok) { Log("download FAILED: " + err); return; }
            Log("downloaded " + new FileInfo(zip).Length + " bytes, unpacking");
            Run("tar", "-xf \"" + zip + "\" -C \"" + ButlerDir + "\"", code =>
            {
                Log(File.Exists(ButlerExe) ? "butler ready: " + ButlerExe : "unpack FAILED (exit " + code + ")");
                if (File.Exists(ButlerExe)) Run(ButlerExe, "version", null);
            });
        };
        EditorApplication.update += tick;
    }

    [MenuItem(Menu + "2  Log in (opens itch.io in your browser)")]
    public static void Login()
    {
        if (!HasButler()) return;
        Log("starting butler login - approve it in the browser tab that opens");
        Run(ButlerExe, "login", code => Log("login finished (exit " + code + ")"));
    }

    [MenuItem(Menu + "3  Push Cat Runner web build")]
    public static void PushCatRunner() => Push(CatRunnerBuild, CatRunnerTarget);

    [MenuItem(Menu + "4  Push Lone Hero web build")]
    public static void PushLoneHero() => Push(LoneHeroBuild, LoneHeroTarget);

    // the Shape Survivor folder also holds an old upload zip, so zips are skipped
    [MenuItem(Menu + "5  Push Shape Survivor web build")]
    public static void PushShapeSurvivor() => Push(ShapeSurvivorBuild, ShapeSurvivorTarget, " --ignore \"*.zip\"");

    [MenuItem(Menu + "Status (writes Temp/ItchPublish.txt)")]
    public static void Status()
    {
        string creds = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "itch", "butler_creds");
        Log("status: butler " + (File.Exists(ButlerExe) ? "present" : "missing") +
            ", logged in " + (File.Exists(creds) ? "yes" : "no") +
            ", CR build " + (File.Exists(Path.Combine(CatRunnerBuild, "index.html")) ? "found" : "missing") +
            ", LH build " + (File.Exists(Path.Combine(LoneHeroBuild, "index.html")) ? "found" : "missing"));
    }

    static void Push(string folder, string target, string extra = "")
    {
        if (!HasButler()) return;
        if (!File.Exists(Path.Combine(folder, "index.html"))) { Log("no index.html in " + folder + " - build first"); return; }
        string version = DateTime.Now.ToString("yyyy.MM.dd-HHmm");
        Log("pushing " + folder + " -> " + target + " (version " + version + ")");
        Run(ButlerExe, "push \"" + folder + "\" " + target + " --userversion " + version + extra,
            code => Log("push " + target + (code == 0 ? " DONE" : " FAILED (exit " + code + ")")));
    }

    static bool HasButler()
    {
        if (File.Exists(ButlerExe)) return true;
        Log("butler is missing - run step 1 first");
        return false;
    }

    static void Run(string exe, string args, Action<int> done)
    {
        try
        {
            var p = new Process
            {
                StartInfo = new ProcessStartInfo(exe, args)
                {
                    UseShellExecute = false, CreateNoWindow = true,
                    RedirectStandardOutput = true, RedirectStandardError = true,
                    WorkingDirectory = Path.GetFullPath(".")
                },
                EnableRaisingEvents = true
            };
            p.OutputDataReceived += (s, e) => { if (!string.IsNullOrEmpty(e.Data)) Log("  " + e.Data); };
            p.ErrorDataReceived += (s, e) => { if (!string.IsNullOrEmpty(e.Data)) Log("  ! " + e.Data); };
            p.Exited += (s, e) =>
            {
                int code = p.ExitCode;
                if (done != null) EditorApplication.delayCall += () => done(code);
            };
            p.Start();
            p.BeginOutputReadLine();
            p.BeginErrorReadLine();
        }
        catch (Exception ex) { Log("could not start " + exe + ": " + ex.Message); }
    }
}
#endif
