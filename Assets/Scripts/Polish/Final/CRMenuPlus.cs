using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// FINAL UI (Cat Runner): upgrades the cute main menu of the new UI without changing its look:
///   - a SETTINGS button between PLAY and EXIT (EXIT is still hidden in the web build)
///   - the BEST badge becomes a best card with your paw stamps (5 / 10 / 20 / 30 / 50 coins)
///   - a row of key caps (ENTER play, A D move, SPACE jump, ESC pause) and a small credit
///   - ENTER or SPACE starts the game
/// </summary>
public class CRMenuPlus : MonoBehaviour
{
    private GameObject root;
    private Button play;
    private CRSettingsPanel settings;
    private GameObject overlay;
    private bool starting;
    private RectTransform bestCard;

    public void Init(GameObject menuRoot) { root = menuRoot; }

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
        var k = CRFinal.Kit;
        gameObject.AddComponent<CRAudioMix>();
        var rootRt = (RectTransform)root.transform;

        // ---------------- button card: PLAY / SETTINGS / EXIT
        var card = Find(root.transform, "Button Card") as RectTransform;
        var playT = Find(root.transform, "Play Button");
        var exitT = Find(root.transform, "Exit Button");
        if (playT != null) play = playT.GetComponent<Button>();
        if (card != null)
        {
            var sb = CRUI.Button(card, "Settings Button", k.panelBeige, k.tileGear, "SETTINGS", new Vector2(480f, 100f), 70f, OpenSettings);
            sb.transform.SetSiblingIndex(playT != null ? playT.GetSiblingIndex() + 1 : 1);
            Resize(playT, 120f, 92f);
            Resize(exitT, 100f, 70f);
            var vlg = card.GetComponent<VerticalLayoutGroup>();
            if (vlg != null)
            {
                vlg.padding = new RectOffset(70, 70, 54, 48);
                vlg.spacing = 18f;
            }
            card.anchoredPosition = new Vector2(card.anchoredPosition.x, -20f);
        }

        // ---------------- best card with paw stamps (replaces the small BEST badge)
        var badge = Find(root.transform, "Best Badge");
        if (badge != null) badge.gameObject.SetActive(false);
        bestCard = BuildBestCard(rootRt);

        // ---------------- controls row + credit
        CRUI.KeyRow(rootRt, new Vector2(0f, -476f), 36f, false,
                    "#ENTER", "PLAY", "|", "#A", "#D", "MOVE", "|", "#SPACE", "JUMP", "|", "#ESC", "PAUSE");
        CRUI.Text(CRUI.Place(CRUI.Node("Credit", rootRt), new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(-26f, 12f), new Vector2(420f, 46f)),
                  "by Oliver Tong", 36f, CRUI.Cream, TextAlignmentOptions.Right, true);

        // ---------------- settings overlay
        var c = CRUI.Canvas("CR Settings Overlay", 50);
        c.transform.SetParent(transform, false);
        overlay = c.gameObject;
        var shade = CRUI.Stretch(CRUI.Node("Shade", c.transform));
        CRUI.Solid(shade, new Color(CRUI.Dark.r, CRUI.Dark.g, CRUI.Dark.b, 0.75f), true);
        settings = CRSettingsPanel.Create(c.transform, new Vector2(0f, -10f));
        settings.Closed = () => overlay.SetActive(false);
        overlay.SetActive(false);

        StartCoroutine(PopIn(bestCard, 0.15f));
    }

    private static void Resize(Transform button, float height, float fontSize)
    {
        if (button == null) return;
        var le = button.GetComponent<LayoutElement>();
        if (le != null) le.preferredHeight = height;
        var label = button.Find("Label");
        if (label != null)
        {
            var t = label.GetComponent<TextMeshProUGUI>();
            if (t != null) t.fontSize = fontSize;
        }
    }

    private RectTransform BuildBestCard(RectTransform parent)
    {
        var k = CRFinal.Kit;
        int best = PlayerPrefs.GetInt("HighScore", 0);
        int reached = CRStamps.Reached(best);

        var plate = CRUI.At(CRUI.Node("Best Card", parent), new Vector2(0f, -322f), new Vector2(780f, 132f));
        CRUI.Panel(plate, k.panelTan);
        CRUI.Img(CRUI.Place(CRUI.Node("Cat Face", plate), new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(22f, 4f),
                            CRUI.IconSize(k.iconCatface, 4.2f)), k.iconCatface);
        CRUI.Text(CRUI.Place(CRUI.Node("Best", plate), new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(130f, 22f), new Vector2(270f, 70f)),
                  "BEST " + best, 74f, CRUI.Cream, TextAlignmentOptions.Left, true);
        CRUI.Text(CRUI.Place(CRUI.Node("Rank", plate), new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(132f, -32f), new Vector2(270f, 44f)),
                  reached >= 0 ? CRStamps.Name[reached] : "NO STAMP YET", 42f, CRUI.Cream, TextAlignmentOptions.Left, true);

        for (int i = 0; i < CRStamps.Need.Length; i++)
        {
            bool got = i <= reached;
            float x = 430f + i * 74f;
            var paw = CRUI.Img(CRUI.Place(CRUI.Node("Paw " + CRStamps.Need[i], plate), new Vector2(0f, 0.5f), new Vector2(0.5f, 0.5f),
                                          new Vector2(x, 16f), new Vector2(60f, 56f)), CRStamps.Paw(i));
            paw.color = got ? Color.white : new Color(0.45f, 0.4f, 0.38f, 0.45f);
            var num = CRUI.Text(CRUI.Place(CRUI.Node("Need", plate), new Vector2(0f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(x, -36f), new Vector2(72f, 40f)),
                                CRStamps.Need[i].ToString(), 36f, CRUI.Cream, TextAlignmentOptions.Center, true);
            num.alpha = got ? 1f : 0.5f;
        }
        return plate;
    }

    private IEnumerator PopIn(RectTransform rt, float delay)
    {
        rt.localScale = Vector3.zero;
        yield return new WaitForSecondsRealtime(delay);
        float t = 0f;
        while (t < 0.35f)
        {
            t += Time.unscaledDeltaTime;
            rt.localScale = Vector3.one * CRUI.BackOut(t / 0.35f);
            yield return null;
        }
        rt.localScale = Vector3.one;
    }

    private void OpenSettings()
    {
        overlay.SetActive(true);
        settings.Open();
    }

    private void Update()
    {
        if (overlay != null && overlay.activeSelf)
        {
            if (Input.GetKeyDown(KeyCode.Escape)) settings.Close();
            return;
        }
        if (starting || play == null || !play.isActiveAndEnabled) return;
        if (Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.KeypadEnter) || Input.GetKeyDown(KeyCode.Space))
        {
            starting = true;
            SfxPlayer.Play(ProceduralSfx.Click, 0.7f);
            UiPunch.Pop(play, 0.2f, 0.3f);
            play.onClick.Invoke();
        }
    }
}
