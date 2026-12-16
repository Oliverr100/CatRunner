using System;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// FINAL UI (Cat Runner): starts the final UI layer.
///
/// Nothing is added to the scenes. When a scene loads, this looks for the "new UI" made by
/// Tools > Polish > Build New UI. If it is there and switched on, the matching helper is added:
///   MainMenu  (NewUI_Menu) -> CRMenuPlus : Settings button, best card with paw stamps, controls row, ENTER to play
///   Gameplay  (NewUI_HUD)  -> CRGamePlus : READY 3-2-1 GO, speed meter, stamp bar, pause, settings, new Game Over card
/// With the old UI, or with the layer turned off (Tools > Polish > Final UI > Turn OFF), nothing changes.
/// </summary>
public static class CRFinal
{
    private static CRFinalKit kit;
    private static bool loaded;

    public static CRFinalKit Kit
    {
        get
        {
            if (!loaded || kit == null)
            {
                kit = Resources.Load<CRFinalKit>("CRFinalKit");
                loaded = true;
            }
            return kit;
        }
    }

    /// <summary>True when the final UI layer is installed and switched on.</summary>
    public static bool On => Kit != null && Kit.on && Kit.font != null && Kit.panelCream != null;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void Boot()
    {
        loaded = false;
        SceneManager.sceneLoaded -= OnSceneLoaded;
        SceneManager.sceneLoaded += OnSceneLoaded;
    }

    // The project uses "Enter Play Mode Options" (no scene reload), so the first scene does not raise
    // sceneLoaded in the editor. This picks it up; OnSceneLoaded skips scenes that are already set up.
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void FirstScene()
    {
        for (int i = 0; i < SceneManager.sceneCount; i++)
        {
            var s = SceneManager.GetSceneAt(i);
            if (s.isLoaded) OnSceneLoaded(s, LoadSceneMode.Single);
        }
    }

    private static void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        if (!On) return;
        if (ActiveRoot(scene, "CR Final UI (menu)") != null || ActiveRoot(scene, "CR Final UI (game)") != null) return;

        GameObject menuRoot = ActiveRoot(scene, "NewUI_Menu");
        if (menuRoot != null)
        {
            var go = new GameObject("CR Final UI (menu)");
            SceneManager.MoveGameObjectToScene(go, scene);
            go.AddComponent<CRMenuPlus>().Init(menuRoot);
            return;
        }

        GameObject hudRoot = ActiveRoot(scene, "NewUI_HUD");
        if (hudRoot != null)
        {
            var go = new GameObject("CR Final UI (game)");
            SceneManager.MoveGameObjectToScene(go, scene);
            go.AddComponent<CRGamePlus>().Init(hudRoot);
        }
    }

    private static GameObject ActiveRoot(Scene scene, string name)
    {
        foreach (var g in scene.GetRootGameObjects())
            if (g.name == name && g.activeSelf) return g;
        return null;
    }

    /// <summary>
    /// Called by CatGameOverUI.Show. Returns true when the final Game Over card took over.
    /// </summary>
    public static bool TryShowResults(int score, int best, bool newBest)
    {
        if (!On || CRGamePlus.Instance == null) return false;
        CRGamePlus.Instance.ShowResults(score, best, newBest);
        return true;
    }
}

/// <summary>FINAL UI (Cat Runner): player options, saved in PlayerPrefs.</summary>
public static class CRSettings
{
    public static event Action Changed;

    public static float Music { get => PlayerPrefs.GetFloat("CR_Music", 1f); set { PlayerPrefs.SetFloat("CR_Music", Mathf.Clamp01(value)); Changed?.Invoke(); } }
    public static float Sfx { get => PlayerPrefs.GetFloat("CR_Sfx", 1f); set { PlayerPrefs.SetFloat("CR_Sfx", Mathf.Clamp01(value)); Changed?.Invoke(); } }
    public static bool Shake { get => PlayerPrefs.GetInt("CR_Shake", 1) == 1; set { PlayerPrefs.SetInt("CR_Shake", value ? 1 : 0); Changed?.Invoke(); } }
    public static bool Countdown { get => PlayerPrefs.GetInt("CR_Countdown", 1) == 1; set { PlayerPrefs.SetInt("CR_Countdown", value ? 1 : 0); Changed?.Invoke(); } }
    public static bool Hints { get => PlayerPrefs.GetInt("CR_Hints", 1) == 1; set { PlayerPrefs.SetInt("CR_Hints", value ? 1 : 0); Changed?.Invoke(); } }

    public static void Save() => PlayerPrefs.Save();

    public static void ResetAll()
    {
        foreach (var k in new[] { "CR_Music", "CR_Sfx", "CR_Shake", "CR_Countdown", "CR_Hints" }) PlayerPrefs.DeleteKey(k);
        PlayerPrefs.Save();
        Changed?.Invoke();
    }
}

/// <summary>
/// FINAL UI (Cat Runner): paw stamps - little ranks for the number of coins in one run.
/// </summary>
public static class CRStamps
{
    public static readonly int[] Need = { 5, 10, 20, 30, 50 };
    public static readonly string[] Name = { "KITTEN", "ALLEY CAT", "TOP CAT", "CAT BOSS", "LEGEND" };

    /// <summary>Index of the best stamp reached with this many coins, or -1.</summary>
    public static int Reached(int coins)
    {
        int r = -1;
        for (int i = 0; i < Need.Length; i++) if (coins >= Need[i]) r = i;
        return r;
    }

    public static Sprite Paw(int index)
    {
        var k = CRFinal.Kit;
        if (k == null || k.paws == null || index < 0 || index >= k.paws.Length) return null;
        return k.paws[index];
    }
}
