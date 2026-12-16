using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// FINAL UI (Cat Runner): applies the MUSIC and SOUND volume options to the game's own audio.
/// Your music tracks (main_menu / gameplay_music) stay exactly the same - only their volume follows the
/// MUSIC slider, and they are quietened while the game is paused. Every other sound follows SOUND.
/// </summary>
public class CRAudioMix : MonoBehaviour
{
    public static CRAudioMix Instance { get; private set; }

    private readonly Dictionary<AudioSource, float> baseVolume = new Dictionary<AudioSource, float>();
    private readonly List<AudioSource> music = new List<AudioSource>();
    private float duck = 1f, duckTarget = 1f;
    private float appliedMusic = -1f, appliedSfx = -1f;
    private float nextScan;

    private void Awake()
    {
        Instance = this;
        CRSettings.Changed += OnSettingsChanged;
    }

    private void OnDestroy()
    {
        CRSettings.Changed -= OnSettingsChanged;
        if (Instance == this) Instance = null;
    }

    private void Start()
    {
        Scan();
        OnSettingsChanged();
    }

    /// <summary>1 = normal, lower = quieter music (pause).</summary>
    public void Duck(float to) { duckTarget = Mathf.Clamp01(to); }

    private static bool IsMusic(AudioSource s)
    {
        string n = s.gameObject.name.ToLowerInvariant();
        if (n.Contains("music")) return true;
        if (s.clip == null) return false;
        string c = s.clip.name.ToLowerInvariant();
        return c.Contains("music") || c.Contains("main_menu");
    }

    private void Scan()
    {
        foreach (var s in FindObjectsOfType<AudioSource>(true))
        {
            if (s == null || baseVolume.ContainsKey(s)) continue;
            if (s.gameObject.name == "SfxPlayer") continue;   // the SfxPlayer pool uses its own master volume
            baseVolume[s] = s.volume;
            if (IsMusic(s)) music.Add(s);
            else s.volume = baseVolume[s] * CRSettings.Sfx;
        }
    }

    private void OnSettingsChanged()
    {
        float sfx = CRSettings.Sfx;
        SfxPlayer.MasterVolume = 0.8f * sfx;
        if (!Mathf.Approximately(sfx, appliedSfx))
        {
            appliedSfx = sfx;
            foreach (var kv in baseVolume)
                if (kv.Key != null && !music.Contains(kv.Key)) kv.Key.volume = kv.Value * sfx;
        }
        appliedMusic = -1f;   // re-apply music on the next frame
    }

    private void Update()
    {
        if (Time.unscaledTime >= nextScan)
        {
            nextScan = Time.unscaledTime + 0.5f;
            Scan();
        }

        duck = Mathf.MoveTowards(duck, duckTarget, Time.unscaledDeltaTime * 2.5f);
        float m = CRSettings.Music * duck;
        // only touched when the value changes, so the game's own music fade on death still works
        if (!Mathf.Approximately(m, appliedMusic))
        {
            appliedMusic = m;
            foreach (var s in music)
                if (s != null && baseVolume.TryGetValue(s, out float b)) s.volume = b * m;
        }
    }
}
