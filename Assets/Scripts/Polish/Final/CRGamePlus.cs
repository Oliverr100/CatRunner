using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// FINAL UI (Cat Runner): the in-game part of the final UI layer. Added automatically when the
/// Gameplay scene uses the new UI. The game rules are not touched (same speed, same coins, same
/// difficulty steps) - this only adds UI around them:
///   - READY? 3-2-1 GO! with a controls card (both can be switched off in SETTINGS)
///   - SPEED meter + "SPEED UP!" banner every time the critters get faster
///   - "next paw stamp" bar under the score, a stamp banner when you earn one, NEW BEST chip
///   - pause (ESC / P / pause button, or when the browser tab loses focus) with RESUME, RESTART, SETTINGS, MENU
///   - a new animated Game Over card: score count-up, paw stamp, 4 stat tiles, R = retry, ESC = menu
/// </summary>
public class CRGamePlus : MonoBehaviour
{
    public static CRGamePlus Instance { get; private set; }

    private GameObject hudRoot;
    private GameManager gm;
    private PlayerMovement player;
    private CRFinalKit k;

    // run state
    private bool started, paused, dead, resultsShown, leaving;
    private float startTime, runTime, resultsTime;
    private int jumps, topLevel = 1, lastLevel = 1, lastScore = -1, lastStamp = -1, startBest;
    private bool chipShown;
    private float softShake = -1f, hardShake = -1f;

    // HUD
    private RectTransform stampPlate, stampFill, speedPlate, newBestChip;
    private TextMeshProUGUI stampName, stampCount;
    private Image stampPaw;
    private Image[] pips;

    // overlay: banners, countdown, controls card
    private RectTransform bannerRoot, bannerSub, countRoot, readyPanel, hintCard;
    private CanvasGroup bannerGroup, countGroup, hintGroup;
    private TextMeshProUGUI bannerTitle, bannerSubText, countText;
    private Image bannerIcon;
    private readonly Queue<string[]> banners = new Queue<string[]>();
    private readonly Queue<Sprite> bannerIcons = new Queue<Sprite>();
    private Coroutine bannerLoop;
    private bool hintVisible;
    private float bannerHold;   // the game's own NEW BEST! text is on screen until then
    private float hintUntil;

    // pause
    private GameObject pauseCanvas;
    private RectTransform pauseCard;
    private CRSettingsPanel settings;
    private Coroutine slide;

    // results
    private Button retryButton, menuButton;

    private bool CanPause => started && !paused && !dead && !resultsShown && !leaving && gm != null && !gm.IsGameOver;

    public void Init(GameObject hud) { hudRoot = hud; }

    private void Awake() { Instance = this; }

    private void OnDestroy()
    {
        if (Instance == this) Instance = null;
        CRSettings.Changed -= ApplyShake;
        if (player != null)
        {
            player.Jumped -= OnJump;
            player.Died -= OnDied;
        }
    }

    private static Transform Find(Transform t, string name)
    {
        if (t.name == name) return t;
        for (int i = 0; i < t.childCount; i++)
        {
            var r = Find(t.GetChild(i), name);
            if (r != null) return r;
        }
        return null;
    }

    private void Start()
    {
        k = CRFinal.Kit;
        gm = FindObjectOfType<GameManager>();
        player = FindObjectOfType<PlayerMovement>();
        startBest = PlayerPrefs.GetInt("HighScore", 0);
        gameObject.AddComponent<CRAudioMix>();

        if (player != null)
        {
            player.Jumped += OnJump;
            player.Died += OnDied;
        }
        CRSettings.Changed += ApplyShake;
        ApplyShake();

        BuildHud();
        BuildOverlay();
        BuildPause();
        OnScore(gm != null ? gm.score : 0);
        StartCoroutine(Intro());
    }

    private void ApplyShake()
    {
        var gf = GameFeel.Instance;
        if (gf == null) return;
        if (softShake < 0f)
        {
            softShake = gf.softShakeStrength;
            hardShake = gf.hardShakeStrength;
        }
        bool on = CRSettings.Shake;
        gf.softShakeStrength = on ? softShake : 0f;
        gf.hardShakeStrength = on ? hardShake : 0f;
    }

    // =================================================================== difficulty level

    private int MaxLevel
    {
        get
        {
            if (gm == null || gm.difficultyStep <= 0f) return 1;
            return 1 + Mathf.Max(0, Mathf.CeilToInt((gm.maxDifficulty - 1f) / gm.difficultyStep - 0.001f));
        }
    }

    private int Level
    {
        get
        {
            if (gm == null || gm.difficultyStep <= 0f) return 1;
            int lv = 1 + Mathf.RoundToInt((gm.difficultyMultiplier - 1f) / gm.difficultyStep);
            return Mathf.Clamp(lv, 1, MaxLevel);
        }
    }

    // =================================================================== HUD

    private void BuildHud()
    {
        var hud = (RectTransform)hudRoot.transform;

        // pause button top-right; the BEST panel moves a little to the left to make room
        var bestPanel = Find(hud, "Best Panel") as RectTransform;
        if (bestPanel != null) bestPanel.anchoredPosition = new Vector2(-140f, bestPanel.anchoredPosition.y);

        var pb = CRUI.Place(CRUI.Node("Pause Button", hud), new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-36f, -34f), new Vector2(84f, 84f));
        var pimg = CRUI.Img(pb, k.tilePause, true);
        var btn = pb.gameObject.AddComponent<Button>();
        btn.targetGraphic = pimg;
        var nav = btn.navigation; nav.mode = Navigation.Mode.None; btn.navigation = nav;
        pb.gameObject.AddComponent<UiButtonSfx>();
        btn.onClick.AddListener(() => { if (CanPause) Pause(); });
        CRUI.Text(CRUI.Place(CRUI.Node("Pause Key", hud), new Vector2(1f, 1f), new Vector2(0.5f, 1f), new Vector2(-78f, -122f), new Vector2(100f, 34f)),
                  "ESC", 30f, CRUI.Cream, TextAlignmentOptions.Center, true);

        // next paw stamp, under the score
        stampPlate = CRUI.Place(CRUI.Node("Stamp Plate", hud), new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(40f, -172f), new Vector2(380f, 88f));
        CRUI.Panel(stampPlate, k.panelBeige, 5f);
        stampPaw = CRUI.Img(CRUI.Place(CRUI.Node("Paw", stampPlate), new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(14f, 3f), new Vector2(60f, 56f)), CRStamps.Paw(0));
        stampName = CRUI.Text(CRUI.TopLeft(CRUI.Node("Name", stampPlate), new Vector2(88f, -8f), new Vector2(280f, 40f)), "NEXT: KITTEN", 36f, CRUI.Brown, TextAlignmentOptions.Left);
        var bar = CRUI.TopLeft(CRUI.Node("Bar", stampPlate), new Vector2(90f, -52f), new Vector2(178f, 18f));
        CRUI.Solid(bar, CRUI.PinkLine);
        stampFill = CRUI.Node("Fill", bar);
        stampFill.anchorMin = Vector2.zero;
        stampFill.anchorMax = new Vector2(0f, 1f);
        stampFill.offsetMin = stampFill.offsetMax = Vector2.zero;
        CRUI.Solid(stampFill, CRUI.BarFill);
        stampCount = CRUI.Text(CRUI.TopLeft(CRUI.Node("Count", stampPlate), new Vector2(278f, -40f), new Vector2(96f, 40f)), "0/5", 36f, CRUI.Brown, TextAlignmentOptions.Left);

        // SPEED meter, top centre
        speedPlate = CRUI.Place(CRUI.Node("Speed Plate", hud), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -40f), new Vector2(430f, 100f));
        CRUI.Panel(speedPlate, k.panelTan);
        CRUI.Text(CRUI.Place(CRUI.Node("Label", speedPlate), new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(24f, 6f), new Vector2(170f, 70f)),
                  "SPEED", 60f, CRUI.Cream, TextAlignmentOptions.Left, true);
        int n = MaxLevel;
        pips = new Image[n];
        float step = Mathf.Min(36f, 212f / Mathf.Max(1, n));
        for (int i = 0; i < n; i++)
            pips[i] = CRUI.Img(CRUI.Place(CRUI.Node("Pip " + (i + 1), speedPlate), new Vector2(0f, 0.5f), new Vector2(0f, 0.5f),
                                          new Vector2(194f + i * step, 4f), new Vector2(26f, 32f)), k.chevron);
        RefreshPips(Level);
        lastLevel = topLevel = Level;

        // NEW BEST chip under the BEST panel
        newBestChip = CRUI.Place(CRUI.Node("New Best Chip", hud), new Vector2(1f, 1f), new Vector2(0.5f, 0.5f), new Vector2(-305f, -188f), new Vector2(250f, 70f));
        CRUI.Panel(newBestChip, k.panelPink, 4f);
        var ct = CRUI.Text(CRUI.Stretch(CRUI.Node("Text", newBestChip)), "NEW BEST!", 50f, CRUI.Brown);
        ct.rectTransform.offsetMin = new Vector2(0f, 8f);
        newBestChip.localRotation = Quaternion.Euler(0f, 0f, -4f);
        newBestChip.gameObject.SetActive(false);
    }

    private void RefreshPips(int level)
    {
        if (pips == null) return;
        bool max = level >= pips.Length;
        for (int i = 0; i < pips.Length; i++)
            pips[i].color = i < level ? (max ? CRUI.Gold : CRUI.Cream) : CRUI.PipOff;
    }

    private void OnScore(int s)
    {
        bool first = lastScore < 0;
        lastScore = s;

        int reached = CRStamps.Reached(s);
        int next = reached + 1;
        if (next < CRStamps.Need.Length)
        {
            int from = next > 0 ? CRStamps.Need[next - 1] : 0;
            int to = CRStamps.Need[next];
            stampName.text = "NEXT: " + CRStamps.Name[next];
            stampCount.text = s + "/" + to;
            stampFill.anchorMax = new Vector2(Mathf.Clamp01((s - from) / (float)(to - from)), 1f);
            stampPaw.sprite = CRStamps.Paw(next);
            stampPaw.color = new Color(1f, 1f, 1f, 0.55f);
        }
        else
        {
            stampName.text = CRStamps.Name[CRStamps.Name.Length - 1] + "!";
            stampCount.text = s.ToString();
            stampFill.anchorMax = Vector2.one;
            stampPaw.sprite = CRStamps.Paw(CRStamps.Need.Length - 1);
            stampPaw.color = Color.white;
        }

        if (first)
        {
            lastStamp = reached;
            return;
        }

        UiPunch.Pop(stampFill.parent, 0.25f, 0.3f);
        if (reached > lastStamp)
        {
            lastStamp = reached;
            UiPunch.Pop(stampPlate, 0.3f, 0.45f);
            SfxPlayer.Play(ProceduralSfx.Pop, 0.8f, 1.25f);
            QueueBanner("STAMP!", CRStamps.Name[reached], CRStamps.Paw(reached));
        }

        if (!chipShown && startBest > 0 && s > startBest)
        {
            chipShown = true;
            bannerHold = Time.time + 1.6f;
            newBestChip.gameObject.SetActive(true);
            StartCoroutine(PopIn(newBestChip, 0.4f));
        }
    }

    private void OnLevelUp(int level)
    {
        topLevel = Mathf.Max(topLevel, level);
        RefreshPips(level);
        UiPunch.Pop(speedPlate, 0.25f, 0.45f);
        SfxPlayer.Play(ProceduralSfx.Alert, 0.45f);
        bool max = level >= MaxLevel;
        QueueBanner(max ? "MAX SPEED!" : "SPEED UP!", "LEVEL " + level, null);
    }

    private void OnJump() { jumps++; }

    private void OnDied(PlayerMovement.DeathCause cause, Vector3 at)
    {
        if (dead) return;
        dead = true;
        runTime = started ? Time.time - startTime : 0f;
        HideHint();
        banners.Clear();
        bannerIcons.Clear();
    }

    // =================================================================== overlay: banners, countdown, controls card

    private void BuildOverlay()
    {
        var c = CRUI.Canvas("CR Overlay", 30);
        c.transform.SetParent(transform, false);
        var root = (RectTransform)c.transform;

        // banner
        bannerRoot = CRUI.At(CRUI.Node("Banner", root), new Vector2(0f, 250f), new Vector2(660f, 136f));
        CRUI.Panel(bannerRoot, k.panelPink);
        bannerGroup = CRUI.Group(bannerRoot);
        bannerTitle = CRUI.Text(CRUI.Stretch(CRUI.Node("Title", bannerRoot)), "SPEED UP!", 104f, CRUI.Brown);
        bannerTitle.rectTransform.offsetMin = new Vector2(0f, 14f);
        bannerIcon = CRUI.Img(CRUI.Place(CRUI.Node("Icon", bannerRoot), new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(34f, 6f), new Vector2(82f, 76f)), null);
        bannerSub = CRUI.Place(CRUI.Node("Sub", bannerRoot), new Vector2(0.5f, 0f), new Vector2(0.5f, 1f), new Vector2(0f, 10f), new Vector2(300f, 70f));
        CRUI.Panel(bannerSub, k.panelTan, 5f);
        bannerSubText = CRUI.Text(CRUI.Stretch(CRUI.Node("Text", bannerSub)), "LEVEL 2", 52f, CRUI.Cream, TextAlignmentOptions.Center, true);
        bannerSubText.rectTransform.offsetMin = new Vector2(0f, 8f);
        bannerRoot.gameObject.SetActive(false);

        // countdown
        countRoot = CRUI.Stretch(CRUI.Node("Countdown", root));
        countGroup = CRUI.Group(countRoot);
        CRUI.Solid(CRUI.Stretch(CRUI.Node("Shade", countRoot)), new Color(CRUI.Dark.r, CRUI.Dark.g, CRUI.Dark.b, 0.25f));
        readyPanel = CRUI.At(CRUI.Node("Ready", countRoot), new Vector2(0f, 330f), new Vector2(470f, 126f));
        CRUI.Panel(readyPanel, k.panelPink);
        var rt = CRUI.Text(CRUI.Stretch(CRUI.Node("Text", readyPanel)), "READY?", 96f, CRUI.Brown);
        rt.rectTransform.offsetMin = new Vector2(0f, 12f);
        countText = CRUI.Text(CRUI.At(CRUI.Node("Number", countRoot), new Vector2(0f, 110f), new Vector2(700f, 420f)), "3", 380f, CRUI.Cream, TextAlignmentOptions.Center, true);
        countRoot.gameObject.SetActive(false);

        // controls card
        hintCard = CRUI.At(CRUI.Node("Controls Card", root), new Vector2(0f, -386f), new Vector2(840f, 180f));
        CRUI.Panel(hintCard, k.panelCream);
        hintGroup = CRUI.Group(hintCard);
        CRUI.KeyRow(hintCard, new Vector2(0f, 30f), 38f, true, "#A", "#D", "MOVE", "|", "#SPACE", "JUMP");
        CRUI.Text(CRUI.At(CRUI.Node("Line", hintCard), new Vector2(0f, -46f), new Vector2(800f, 56f)), "grab coins - dodge the critters!", 48f, CRUI.PinkLine);
        hintGroup.alpha = 0f;
        hintCard.gameObject.SetActive(false);
    }

    private void QueueBanner(string title, string sub, Sprite icon)
    {
        if (dead || resultsShown) return;
        banners.Enqueue(new[] { title, sub });
        bannerIcons.Enqueue(icon);
        if (bannerLoop == null) bannerLoop = StartCoroutine(BannerLoop());
    }

    private IEnumerator BannerLoop()
    {
        while (banners.Count > 0)
        {
            while (Time.time < bannerHold && !dead && !resultsShown) yield return null;
            if (dead || resultsShown) break;
            var b = banners.Dequeue();
            var icon = bannerIcons.Dequeue();
            bannerTitle.text = b[0];
            bannerSubText.text = b[1];
            bannerSub.gameObject.SetActive(!string.IsNullOrEmpty(b[1]));
            bannerIcon.sprite = icon;
            bannerIcon.gameObject.SetActive(icon != null);
            bannerTitle.rectTransform.offsetMin = new Vector2(icon != null ? 110f : 0f, 14f);
            bannerRoot.gameObject.SetActive(true);
            bannerRoot.anchoredPosition = new Vector2(0f, 250f);

            float t = 0f;
            while (t < 1.45f)
            {
                if (dead || resultsShown) break;
                t += Time.deltaTime;   // game time: the banner waits while paused
                bannerRoot.localScale = Vector3.one * Mathf.LerpUnclamped(0.4f, 1f, CRUI.BackOut(t / 0.3f));
                float fade = Mathf.Clamp01((t - 1.15f) / 0.3f);
                bannerGroup.alpha = 1f - fade;
                bannerRoot.anchoredPosition = new Vector2(0f, 250f + 24f * fade);
                yield return null;
            }
            bannerRoot.gameObject.SetActive(false);
            if (dead || resultsShown) break;
        }
        bannerLoop = null;
    }

    private void ShowHint()
    {
        if (!CRSettings.Hints || hintCard == null) return;
        hintVisible = true;
        hintCard.gameObject.SetActive(true);
        StartCoroutine(FadeGroup(hintGroup, 1f, 0.25f, false));
    }

    private void HideHint()
    {
        if (!hintVisible) return;
        hintVisible = false;
        StartCoroutine(FadeGroup(hintGroup, 0f, 0.4f, true));
    }

    private IEnumerator FadeGroup(CanvasGroup g, float to, float duration, bool disableAtEnd)
    {
        float from = g.alpha, t = 0f;
        while (t < duration)
        {
            t += Time.unscaledDeltaTime;
            g.alpha = Mathf.Lerp(from, to, t / duration);
            yield return null;
        }
        g.alpha = to;
        if (disableAtEnd && to <= 0f) g.gameObject.SetActive(false);
    }

    private IEnumerator Intro()
    {
        yield return null;   // let GameManager.Start run first (it sets the time scale to 1)

        if (CRSettings.Countdown)
        {
            Time.timeScale = 0f;
            if (player != null) player.enabled = false;
            countRoot.gameObject.SetActive(true);
            countGroup.alpha = 1f;
            countText.text = "";
            ShowHint();
            StartCoroutine(PopIn(readyPanel, 0f));
            yield return new WaitForSecondsRealtime(0.4f);

            for (int n = 3; n >= 1; n--)
            {
                countText.text = n.ToString();
                SfxPlayer.Play(ProceduralSfx.Click, 0.9f, 1f + (3 - n) * 0.12f);
                float t = 0f;
                while (t < 0.6f)
                {
                    t += Time.unscaledDeltaTime;
                    float e = CRUI.EaseOut(t / 0.25f);
                    countText.rectTransform.localScale = Vector3.one * Mathf.Lerp(1.6f, 1f, e);
                    countText.alpha = Mathf.Lerp(0.2f, 1f, e);
                    yield return null;
                }
            }

            countText.text = "GO!";
            countText.rectTransform.localScale = Vector3.one * 1.3f;
            SfxPlayer.Play(ProceduralSfx.Pop, 0.9f, 1.35f);
            Time.timeScale = 1f;
            if (player != null) player.enabled = true;
            Begin();

            float f = 0f;
            while (f < 0.45f)
            {
                f += Time.unscaledDeltaTime;
                countGroup.alpha = 1f - CRUI.EaseOut(f / 0.45f);
                countText.rectTransform.localScale = Vector3.one * Mathf.Lerp(1.3f, 1.7f, f / 0.45f);
                yield return null;
            }
            countRoot.gameObject.SetActive(false);
        }
        else
        {
            Begin();
            ShowHint();
        }
    }

    private void Begin()
    {
        started = true;
        startTime = Time.time;
        hintUntil = Time.unscaledTime + 3.5f;
        if (!Application.isFocused) Pause();
    }

    private IEnumerator PopIn(RectTransform rt, float delay)
    {
        rt.localScale = Vector3.zero;
        if (delay > 0f) yield return new WaitForSecondsRealtime(delay);
        float t = 0f;
        while (t < 0.35f)
        {
            t += Time.unscaledDeltaTime;
            rt.localScale = Vector3.one * CRUI.BackOut(t / 0.35f);
            yield return null;
        }
        rt.localScale = Vector3.one;
    }

    // =================================================================== pause

    private void BuildPause()
    {
        var c = CRUI.Canvas("CR Pause", 40);
        c.transform.SetParent(transform, false);
        pauseCanvas = c.gameObject;
        var root = (RectTransform)c.transform;
        CRUI.Solid(CRUI.Stretch(CRUI.Node("Shade", root)), new Color(CRUI.Dark.r, CRUI.Dark.g, CRUI.Dark.b, 0.78f), true);

        pauseCard = CRUI.At(CRUI.Node("Pause Card", root), new Vector2(0f, -20f), new Vector2(580f, 790f));
        CRUI.Panel(pauseCard, k.panelCream, 6f, true);
        CRUI.Img(CRUI.Place(CRUI.Node("Sleeping Cat", pauseCard), new Vector2(0.5f, 1f), new Vector2(0.5f, 0f), new Vector2(0f, -26f),
                            CRUI.IconSize(k.catSleeping, 5f)), k.catSleeping);
        CRUI.Text(CRUI.TopMid(CRUI.Node("Title", pauseCard), new Vector2(0f, -112f), new Vector2(540f, 140f)), "PAUSED", 124f, CRUI.Brown);

        string[] labels = { "RESUME", "RESTART", "SETTINGS", "MENU" };
        Sprite[] icons = { k.iconPlay, k.tileRestart, k.tileGear, k.tileHome };
        System.Action[] actions = { Resume, Restart, OpenSettings, ToMenu };
        for (int i = 0; i < labels.Length; i++)
        {
            var b = CRUI.Button(pauseCard, labels[i] + " Button", i == 0 ? k.panelPink : k.panelBeige, icons[i], labels[i],
                                new Vector2(480f, 104f), 74f, actions[i]);
            CRUI.TopMid((RectTransform)b.transform, new Vector2(0f, -248f - i * 118f), new Vector2(480f, 104f));
        }
        CRUI.KeyRow(pauseCard, new Vector2(0f, -340f), 36f, true, "#ESC", "RESUME");

        settings = CRSettingsPanel.Create(root, new Vector2(370f, -10f));
        settings.Closed = () => SlideCard(0f);
        pauseCanvas.SetActive(false);
    }

    private void Pause()
    {
        if (!CanPause) return;
        paused = true;
        Time.timeScale = 0f;
        if (player != null) player.enabled = false;
        pauseCanvas.SetActive(true);
        settings.gameObject.SetActive(false);
        pauseCard.anchoredPosition = new Vector2(0f, -20f);
        StartCoroutine(PopIn(pauseCard, 0f));
        if (CRAudioMix.Instance != null) CRAudioMix.Instance.Duck(0.35f);
        SfxPlayer.Play(ProceduralSfx.Pop, 0.6f, 0.9f);
    }

    private void Resume()
    {
        if (!paused) return;
        if (settings.IsOpen) settings.gameObject.SetActive(false);
        paused = false;
        pauseCanvas.SetActive(false);
        Time.timeScale = 1f;
        if (player != null) player.enabled = true;
        if (CRAudioMix.Instance != null) CRAudioMix.Instance.Duck(1f);
    }

    private void Restart()
    {
        leaving = true;
        CRSettings.Save();
        if (CRAudioMix.Instance != null) CRAudioMix.Instance.Duck(1f);
        if (gm != null) gm.RestartGame();
    }

    private void ToMenu()
    {
        leaving = true;
        CRSettings.Save();
        if (CRAudioMix.Instance != null) CRAudioMix.Instance.Duck(1f);
        if (gm != null) gm.ExitGame();
    }

    private void OpenSettings()
    {
        settings.Open();
        SlideCard(-430f);
    }

    private void SlideCard(float x)
    {
        if (slide != null) StopCoroutine(slide);
        slide = StartCoroutine(SlideRoutine(x));
    }

    private IEnumerator SlideRoutine(float x)
    {
        float from = pauseCard.anchoredPosition.x, t = 0f;
        while (t < 0.28f)
        {
            t += Time.unscaledDeltaTime;
            pauseCard.anchoredPosition = new Vector2(Mathf.Lerp(from, x, CRUI.EaseOut(t / 0.28f)), -20f);
            yield return null;
        }
        pauseCard.anchoredPosition = new Vector2(x, -20f);
        slide = null;
    }

    private void OnApplicationFocus(bool focus)
    {
        if (!focus && CanPause) Pause();
    }

    private void OnApplicationPause(bool pause)
    {
        if (pause && CanPause) Pause();
    }

    // =================================================================== results (Game Over card)

    public void ShowResults(int score, int best, bool newBest)
    {
        if (leaving || resultsShown) return;
        if (!dead)
        {
            dead = true;
            runTime = started ? Time.time - startTime : 0f;
        }
        resultsShown = true;
        resultsTime = Time.unscaledTime;
        if (paused) { paused = false; pauseCanvas.SetActive(false); }
        if (bannerRoot != null) bannerRoot.gameObject.SetActive(false);
        HideHint();
        StartCoroutine(Results(score, best, newBest));
    }

    private IEnumerator Results(int score, int best, bool newBest)
    {
        var c = CRUI.Canvas("CR Game Over", 45);
        c.transform.SetParent(transform, false);
        var root = (RectTransform)c.transform;

        var shade = CRUI.Solid(CRUI.Stretch(CRUI.Node("Shade", root)), CRUI.Rgb(50, 32, 26, 0), true);
        var card = CRUI.At(CRUI.Node("Card", root), new Vector2(0f, -40f), new Vector2(800f, 840f));
        CRUI.Panel(card, k.panelCream, 6f, true);
        CRUI.Img(CRUI.Place(CRUI.Node("Sleeping Cat", card), new Vector2(0.5f, 1f), new Vector2(0.5f, 0f), new Vector2(0f, -26f),
                            CRUI.IconSize(k.catSleeping, 5f)), k.catSleeping);
        CRUI.Text(CRUI.TopMid(CRUI.Node("Title", card), new Vector2(0f, -96f), new Vector2(760f, 140f)), "GAME OVER", 130f, CRUI.Brown);

        // NEW BEST ribbon
        RectTransform ribbon = null;
        if (newBest)
        {
            ribbon = CRUI.Place(CRUI.Node("New Best Ribbon", card), new Vector2(1f, 1f), new Vector2(0.5f, 0.5f), new Vector2(-70f, -6f), new Vector2(300f, 92f));
            CRUI.Panel(ribbon, k.panelPink);
            var rt = CRUI.Text(CRUI.Stretch(CRUI.Node("Text", ribbon)), "NEW BEST!", 66f, CRUI.Brown);
            rt.rectTransform.offsetMin = new Vector2(0f, 10f);
            ribbon.localRotation = Quaternion.Euler(0f, 0f, -8f);
            ribbon.localScale = Vector3.zero;
        }

        // score with coin
        CRUI.Img(CRUI.TopMid(CRUI.Node("Coin", card), new Vector2(-220f, -262f), new Vector2(124f, 124f)), k.coin);
        var scoreText = CRUI.Text(CRUI.Place(CRUI.Node("Score", card), new Vector2(0.5f, 1f), new Vector2(0f, 0.5f), new Vector2(-138f, -248f), new Vector2(360f, 220f)),
                                  "0", 230f, CRUI.Brown, TextAlignmentOptions.Left);

        // paw stamp
        int reached = CRStamps.Reached(score);
        var stamp = CRUI.Place(CRUI.Node("Stamp", card), new Vector2(0.5f, 1f), new Vector2(0.5f, 0.5f), new Vector2(240f, -258f), new Vector2(210f, 210f));
        var ring = CRUI.Img(CRUI.Stretch(CRUI.Node("Ring", stamp)), k.stampRing);
        ring.color = CRUI.StampRed;
        var paw = CRUI.Img(CRUI.At(CRUI.Node("Paw", stamp), new Vector2(0f, 16f), new Vector2(96f, 90f)), CRStamps.Paw(Mathf.Max(0, reached)));
        var stampLabel = CRUI.Text(CRUI.At(CRUI.Node("Name", stamp), new Vector2(0f, -58f), new Vector2(220f, 44f)),
                                   reached >= 0 ? CRStamps.Name[reached] : "5 = KITTEN", reached >= 0 ? 38f : 32f, CRUI.StampRed);
        if (reached < 0)
        {
            ring.color = new Color(CRUI.StampRed.r, CRUI.StampRed.g, CRUI.StampRed.b, 0.35f);
            paw.color = new Color(1f, 1f, 1f, 0.3f);
            stampLabel.alpha = 0.6f;
        }
        stamp.localRotation = Quaternion.Euler(0f, 0f, -14f);
        var stampGroup = CRUI.Group(stamp);
        stampGroup.alpha = 0f;

        // compare line
        string compare;
        if (newBest) compare = startBest > 0 ? "+" + (score - startBest) + " over your old best!" : "your first record - nice!";
        else if (score == best && score > 0) compare = "you tied your best!";
        else compare = (best - score) + " more to beat your best (" + best + ")";
        var compareText = CRUI.Text(CRUI.TopMid(CRUI.Node("Compare", card), new Vector2(0f, -394f), new Vector2(760f, 60f)), compare, 50f, CRUI.PinkLine);
        compareText.alpha = 0f;

        // stat tiles
        int secs = Mathf.Max(0, Mathf.FloorToInt(runTime));
        string[] labels = { "COINS", "TIME", "TOP SPEED", "JUMPS" };
        string[] values = { score.ToString(), (secs / 60) + ":" + (secs % 60).ToString("00"), "LV " + topLevel, jumps.ToString() };
        var tiles = new RectTransform[labels.Length];
        for (int i = 0; i < labels.Length; i++)
        {
            var tile = CRUI.TopMid(CRUI.Node("Tile " + labels[i], card), new Vector2(-279f + i * 186f, -508f), new Vector2(176f, 140f));
            CRUI.Panel(tile, k.panelBeige, 5f);
            CRUI.Text(CRUI.TopMid(CRUI.Node("Label", tile), new Vector2(0f, -30f), new Vector2(172f, 40f)), labels[i], 34f, CRUI.PinkLine);
            CRUI.Text(CRUI.TopMid(CRUI.Node("Value", tile), new Vector2(0f, -84f), new Vector2(172f, 80f)), values[i], 76f, CRUI.Brown);
            tile.localScale = Vector3.zero;
            tiles[i] = tile;
        }

        // buttons + keys
        retryButton = CRUI.Button(card, "Retry Button", k.panelPink, k.iconPlay, "RETRY", new Vector2(340f, 112f), 80f, Retry);
        CRUI.TopMid((RectTransform)retryButton.transform, new Vector2(-180f, -670f), new Vector2(340f, 112f));
        menuButton = CRUI.Button(card, "Menu Button", k.panelBeige, k.iconPaw, "MENU", new Vector2(340f, 112f), 80f, ToMenu);
        CRUI.TopMid((RectTransform)menuButton.transform, new Vector2(180f, -670f), new Vector2(340f, 112f));
        var keys = CRUI.KeyRow(card, new Vector2(0f, -352f), 34f, true, "#R", "retry", "|", "#ESC", "menu");
        var buttons = new[] { (RectTransform)retryButton.transform, (RectTransform)menuButton.transform, keys };
        foreach (var b in buttons) b.localScale = Vector3.zero;

        SfxPlayer.Play(ProceduralSfx.Pop, 0.6f);

        // timeline
        float countDur = Mathf.Min(0.9f, 0.3f + 0.035f * score);
        float countStart = 0.35f, countEnd = countStart + countDur;
        float stampT = countEnd + 0.12f;
        float tilesT = stampT + 0.2f;
        float buttonsT = tilesT + 0.08f * tiles.Length + 0.15f;
        float end = buttonsT + 0.4f;
        int shown = -1, tileTicks = 0;
        bool stampLanded = false;
        float t = 0f;

        while (t < end)
        {
            t += Time.unscaledDeltaTime;
            if (t > 0.25f && (Input.anyKeyDown || Input.GetMouseButtonDown(0))) t = end;   // click or key skips the show

            shade.color = CRUI.Rgb(50, 32, 26, Mathf.RoundToInt(200 * Mathf.Clamp01(t / 0.25f)));
            card.localScale = Vector3.one * Mathf.LerpUnclamped(0.6f, 1f, CRUI.BackOut(t / 0.45f));
            if (ribbon != null) ribbon.localScale = Vector3.one * (t < 0.5f ? 0f : CRUI.BackOut((t - 0.5f) / 0.35f));

            int v = Mathf.RoundToInt(score * Mathf.Clamp01((t - countStart) / countDur));
            if (v != shown)
            {
                shown = v;
                scoreText.text = v.ToString();
                if (v > 0 && t < end) SfxPlayer.Play(ProceduralSfx.Click, 0.3f, 1.2f + 0.4f * v / Mathf.Max(1, score));
            }

            float st = (t - stampT) / 0.2f;
            if (st > 0f)
            {
                stampGroup.alpha = Mathf.Clamp01(st * 2f);
                stamp.localScale = Vector3.one * Mathf.Lerp(2.2f, 1f, CRUI.EaseOut(st));
                if (!stampLanded && st >= 1f)
                {
                    stampLanded = true;
                    if (t < end)
                    {
                        SfxPlayer.Play(ProceduralSfx.Land, 1f, 0.9f);
                        UiPunch.Pop(card, 0.03f, 0.25f);
                    }
                }
            }
            compareText.alpha = Mathf.Clamp01((t - countEnd) / 0.25f);

            for (int i = 0; i < tiles.Length; i++)
            {
                float lt = (t - tilesT - i * 0.08f) / 0.3f;
                tiles[i].localScale = Vector3.one * (lt <= 0f ? 0f : CRUI.BackOut(lt));
                if (lt > 0f && tileTicks <= i)
                {
                    tileTicks = i + 1;
                    if (t < end) SfxPlayer.Play(ProceduralSfx.Pop, 0.35f, 1.1f + i * 0.08f);
                }
            }
            for (int i = 0; i < buttons.Length; i++)
            {
                float lt = (t - buttonsT - i * 0.06f) / 0.3f;
                buttons[i].localScale = Vector3.one * (lt <= 0f ? 0f : CRUI.BackOut(lt));
            }
            yield return null;
        }

        shade.color = CRUI.Rgb(50, 32, 26, 200);
        card.localScale = Vector3.one;
        if (ribbon != null) ribbon.localScale = Vector3.one;
        scoreText.text = score.ToString();
        stampGroup.alpha = 1f;
        stamp.localScale = Vector3.one;
        compareText.alpha = 1f;
        foreach (var tile in tiles) tile.localScale = Vector3.one;
        foreach (var b in buttons) b.localScale = Vector3.one;
    }

    private void Retry()
    {
        leaving = true;
        if (gm != null) gm.RestartGame();
    }

    // =================================================================== update

    private void Update()
    {
        if (gm == null) return;

        if (resultsShown)
        {
            if (!leaving && Time.unscaledTime - resultsTime > 0.6f)
            {
                if (Input.GetKeyDown(KeyCode.R) || Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.KeypadEnter)) Retry();
                else if (Input.GetKeyDown(KeyCode.Escape)) ToMenu();
            }
            return;
        }

        if (paused)
        {
            if (Input.GetKeyDown(KeyCode.Escape) || Input.GetKeyDown(KeyCode.P))
            {
                if (settings.IsOpen) settings.Close();
                else Resume();
            }
            return;
        }

        if ((Input.GetKeyDown(KeyCode.Escape) || Input.GetKeyDown(KeyCode.P)) && CanPause) Pause();

        if (gm.score != lastScore) OnScore(gm.score);

        int lv = Level;
        if (lv > lastLevel) OnLevelUp(lv);
        lastLevel = lv;

        if (hintVisible && started && Time.unscaledTime > hintUntil - 2.3f)
        {
            bool moved = player != null && (Mathf.Abs(player.MoveInput) > 0.1f || jumps > 0);
            if (moved || Time.unscaledTime > hintUntil) HideHint();
        }

#if UNITY_EDITOR
        // test keys (editor only): F6 = +1 coin, F8 = +3 coins, F9 = game over
        if (started && !dead)
        {
            if (Input.GetKeyDown(KeyCode.F6)) gm.AddScore();
            if (Input.GetKeyDown(KeyCode.F8)) { gm.AddScore(); gm.AddScore(); gm.AddScore(); }
            if (Input.GetKeyDown(KeyCode.F9)) gm.TriggerGameOver();
        }
#endif
    }
}
