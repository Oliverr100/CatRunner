using System.Collections.Generic;
using System.IO;
using System.Linq;
using TMPro;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

/// <summary>
/// FINAL UI (Cat Runner), editor only.
///
/// Tools > Polish > Final UI > Setup        imports CatRunnerUI2.png and fills Assets/Polish/Resources/CRFinalKit.asset
/// Tools > Polish > Final UI > Turn ON/OFF  switches the final UI layer (and the custom web page) on or off
/// Tools > Polish > Final UI > Test > ...   test helpers (reset options, pretend a low best score to see NEW BEST)
/// Tools > Polish > Final UI > WebGL Test Build (no browser)  builds to Builds/WebGL-Test, summary in Temp/CRBuild.txt
///
/// In play mode (editor only): F6 = +1 coin, F8 = +3 coins (speed up), F9 = game over.
/// </summary>
public static class CRFinalSetup
{
    private const string Sheet1 = "Assets/Polish/UI/CatRunnerUI.png";
    private const string Sheet2 = "Assets/Polish/UI/CatRunnerUI2.png";
    private const string TilesPath = "Assets/MorningAdventuresV2/MorningAdventuresV2/MorningSheet.png";
    private const string KitPath = "Assets/Polish/Resources/CRFinalKit.asset";
    private const string TemplateFolder = "Assets/WebGLTemplates/CatRunner";
    private const string RealBestKey = "CR_RealBest_Backup";

    private static SpriteMetaData Meta(string name, int x, int y, int w, int h)
    {
        return new SpriteMetaData
        {
            name = name,
            rect = new Rect(x, y, w, h),
            border = Vector4.zero,
            alignment = (int)SpriteAlignment.Center,
            pivot = new Vector2(0.5f, 0.5f),
        };
    }

    private static void ImportSheet2()
    {
        var ti = (TextureImporter)AssetImporter.GetAtPath(Sheet2);
        if (ti == null) { Debug.LogError("[Final UI] Missing " + Sheet2); return; }
        ti.textureType = TextureImporterType.Sprite;
        ti.spriteImportMode = SpriteImportMode.Multiple;
        ti.spritePixelsPerUnit = 100;
        ti.filterMode = FilterMode.Point;
        ti.textureCompression = TextureImporterCompression.Uncompressed;
        ti.mipmapEnabled = false;
        ti.alphaIsTransparency = true;
        var metas = new List<SpriteMetaData>
        {
            Meta("paw_white", 0, 34, 15, 14),
            Meta("paw_grey", 16, 34, 15, 14),
            Meta("paw_ginger", 32, 34, 15, 14),
            Meta("paw_dark", 48, 34, 15, 14),
            Meta("paw_blue", 64, 34, 15, 14),
            Meta("paw_peach", 80, 34, 15, 14),
            Meta("tile_pause", 96, 34, 14, 14),
            Meta("tile_gear", 112, 34, 14, 14),
            Meta("tile_restart", 128, 34, 14, 14),
            Meta("tile_home", 144, 34, 14, 14),
            Meta("tile_music", 160, 34, 14, 14),
            Meta("tile_sound", 176, 34, 14, 14),
            Meta("tile_shake", 192, 34, 14, 14),
            Meta("tile_three", 208, 34, 14, 14),
            Meta("tile_eye", 224, 34, 14, 14),
            Meta("tile_full", 240, 34, 14, 14),
            Meta("chevron", 0, 22, 8, 10),
            Meta("white", 16, 28, 4, 4),
            Meta("stamp_ring", 32, 0, 32, 32),
        };
#pragma warning disable 618
        ti.spritesheet = metas.ToArray();
#pragma warning restore 618
        ti.SaveAndReimport();
    }

    private static Dictionary<string, Sprite> Sprites(string path)
    {
        var d = new Dictionary<string, Sprite>();
        foreach (var s in AssetDatabase.LoadAllAssetsAtPath(path).OfType<Sprite>()) d[s.name] = s;
        return d;
    }

    private static readonly List<string> missing = new List<string>();

    private static Sprite Get(Dictionary<string, Sprite> d, string name)
    {
        if (d.TryGetValue(name, out var s)) return s;
        missing.Add(name);
        return null;
    }

    [MenuItem("Tools/Polish/Final UI/Setup (import sprites + kit)", false, 100)]
    public static void Setup()
    {
        missing.Clear();
        ImportSheet2();

        var kit = AssetDatabase.LoadAssetAtPath<CRFinalKit>(KitPath);
        bool isNew = kit == null;
        if (isNew) kit = ScriptableObject.CreateInstance<CRFinalKit>();

        var s1 = Sprites(Sheet1);
        var s2 = Sprites(Sheet2);
        var tiles = Sprites(TilesPath);

        kit.font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>("Assets/Polish/Resources/PolishUiFont.asset");
        kit.outline = AssetDatabase.LoadAssetAtPath<Material>("Assets/Polish/Resources/PolishUiFontOutline.mat");
        kit.pinkOutline = AssetDatabase.LoadAssetAtPath<Material>("Assets/Polish/Resources/PolishUiFontPinkOutline.mat");
        if (kit.font == null) missing.Add("PolishUiFont.asset (run Tools > Polish > Build New UI first)");

        kit.panelCream = Get(s1, "panel_cream");
        kit.panelPink = Get(s1, "panel_pink");
        kit.panelTan = Get(s1, "panel_tan");
        kit.panelBeige = Get(s1, "panel_beige");
        kit.iconPlay = Get(s1, "icon_play");
        kit.iconX = Get(s1, "icon_x");
        kit.iconPaw = Get(s1, "icon_paw");
        kit.iconCatface = Get(s1, "icon_catface");
        kit.catSleeping = Get(s1, "cat_sleeping");
        kit.coin = Get(tiles, "MorningSheet_30");

        kit.paws = new[] { Get(s2, "paw_white"), Get(s2, "paw_grey"), Get(s2, "paw_ginger"), Get(s2, "paw_dark"), Get(s2, "paw_blue") };
        kit.pawKnob = Get(s2, "paw_peach");
        kit.tilePause = Get(s2, "tile_pause");
        kit.tileGear = Get(s2, "tile_gear");
        kit.tileRestart = Get(s2, "tile_restart");
        kit.tileHome = Get(s2, "tile_home");
        kit.tileMusic = Get(s2, "tile_music");
        kit.tileSound = Get(s2, "tile_sound");
        kit.tileShake = Get(s2, "tile_shake");
        kit.tileThree = Get(s2, "tile_three");
        kit.tileEye = Get(s2, "tile_eye");
        kit.tileFull = Get(s2, "tile_full");
        kit.chevron = Get(s2, "chevron");
        kit.white = Get(s2, "white");
        kit.stampRing = Get(s2, "stamp_ring");

        if (isNew)
        {
            Directory.CreateDirectory(Path.GetDirectoryName(KitPath));
            AssetDatabase.CreateAsset(kit, KitPath);
        }
        else EditorUtility.SetDirty(kit);
        AssetDatabase.SaveAssets();
        SetTemplate(kit.on);

        string report = missing.Count == 0 ? "all sprites found" : "MISSING: " + string.Join(", ", missing);
        File.WriteAllText("Temp/CRSetup.txt", "kit: " + KitPath + "\non: " + kit.on + "\n" + report + "\ntemplate: " + PlayerSettings.WebGL.template);
        Debug.Log("[Final UI] Setup done (" + report + "). Final UI is " + (kit.on ? "ON" : "OFF") + ".");
    }

    private static void SetTemplate(bool on)
    {
        if (on && Directory.Exists(TemplateFolder)) PlayerSettings.WebGL.template = "PROJECT:CatRunner";
        else if (!on) PlayerSettings.WebGL.template = "APPLICATION:Default";
    }

    private static void Switch(bool on)
    {
        var kit = AssetDatabase.LoadAssetAtPath<CRFinalKit>(KitPath);
        if (kit == null) { Setup(); kit = AssetDatabase.LoadAssetAtPath<CRFinalKit>(KitPath); }
        if (kit == null) return;
        kit.on = on;
        EditorUtility.SetDirty(kit);
        AssetDatabase.SaveAssets();
        SetTemplate(on);
        Debug.Log("[Final UI] Final UI layer is now " + (on ? "ON" : "OFF (the game looks exactly like before)") + ".");
    }

    [MenuItem("Tools/Polish/Final UI/Turn ON", false, 120)]
    public static void TurnOn() => Switch(true);

    [MenuItem("Tools/Polish/Final UI/Turn OFF", false, 121)]
    public static void TurnOff() => Switch(false);

    [MenuItem("Tools/Polish/Final UI/Test/Reset options (music, sound, shake...)", false, 140)]
    public static void ResetOptions()
    {
        CRSettings.ResetAll();
        Debug.Log("[Final UI] Options reset to default.");
    }

    [MenuItem("Tools/Polish/Final UI/Test/Pretend best = 2 (to see NEW BEST)", false, 141)]
    public static void PretendBest()
    {
        if (!EditorPrefs.HasKey(RealBestKey)) EditorPrefs.SetInt(RealBestKey, PlayerPrefs.GetInt("HighScore", 0));
        PlayerPrefs.SetInt("HighScore", 2);
        PlayerPrefs.Save();
        Debug.Log("[Final UI] Best score set to 2 for testing. Real best (" + EditorPrefs.GetInt(RealBestKey) + ") is kept - use Restore real best.");
    }

    [MenuItem("Tools/Polish/Final UI/Test/Restore real best", false, 142)]
    public static void RestoreBest()
    {
        if (!EditorPrefs.HasKey(RealBestKey)) { Debug.Log("[Final UI] Nothing to restore (best = " + PlayerPrefs.GetInt("HighScore", 0) + ")."); return; }
        int real = EditorPrefs.GetInt(RealBestKey);
        PlayerPrefs.SetInt("HighScore", Mathf.Max(real, 0));
        PlayerPrefs.Save();
        EditorPrefs.DeleteKey(RealBestKey);
        Debug.Log("[Final UI] Real best restored: " + real);
    }

    [MenuItem("Tools/Polish/Final UI/WebGL Test Build (no browser)", false, 160)]
    public static void WebGLTest() => Build("Builds/WebGL-Test", "Temp/CRBuild.txt");

    private static void Build(string folder, string summaryFile)
    {
        string[] scenes = EditorBuildSettings.scenes.Where(s => s.enabled).Select(s => s.path).ToArray();
        var options = new BuildPlayerOptions
        {
            scenes = scenes,
            locationPathName = folder,
            target = BuildTarget.WebGL,
            options = BuildOptions.None,
        };
        BuildReport report = BuildPipeline.BuildPlayer(options);
        BuildSummary s = report.summary;
        string text = "result: " + s.result
                      + "\ntemplate: " + PlayerSettings.WebGL.template
                      + "\nscenes: " + string.Join(", ", scenes)
                      + "\nsize: " + (s.totalSize / (1024f * 1024f)).ToString("0.0") + " MB"
                      + "\ntime: " + s.totalTime
                      + "\nerrors: " + s.totalErrors + "  warnings: " + s.totalWarnings
                      + "\noutput: " + s.outputPath;
        foreach (var step in report.steps)
            foreach (var msg in step.messages)
                if (msg.type == LogType.Error || msg.type == LogType.Exception)
                    text += "\nERROR in " + step.name + ": " + msg.content;
        Directory.CreateDirectory("Temp");
        File.WriteAllText(summaryFile, text);
        Debug.Log("[Final UI] WebGL build: " + s.result + " -> " + folder);
    }
}
