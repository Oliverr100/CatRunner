using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// POLISH (UI): the cute Game Over card. GameManager calls Show() when the cat dies (instead of the old
/// Nova panel). The card pops in with a bounce, the rows and buttons follow one after another, and the
/// score counts up. Everything runs on unscaled time because the game is frozen at that moment.
/// </summary>
public class CatGameOverUI : MonoBehaviour
{
    public Image shade;
    public RectTransform card;
    public TextMeshProUGUI scoreValue;
    public TextMeshProUGUI bestValue;
    public GameObject newBestRibbon;
    public Button retryButton;
    public Button menuButton;
    [Tooltip("Pop in one after another, after the card.")]
    public RectTransform[] popIn;

    public float cardDuration = 0.45f;
    public float stagger = 0.08f;
    public float countUpTime = 0.6f;

    private GameManager gameManager;
    private float shadeAlpha = 0.6f;
    private bool hooked;

    private void Hook()
    {
        if (hooked) return;
        hooked = true;
        gameManager = FindObjectOfType<GameManager>();
        if (shade != null) shadeAlpha = shade.color.a;
        if (retryButton != null) retryButton.onClick.AddListener(() => { if (gameManager != null) gameManager.RestartGame(); });
        if (menuButton != null) menuButton.onClick.AddListener(() => { if (gameManager != null) gameManager.ExitGame(); });
    }

    public void Show(int score, int best, bool newBest)
    {
        if (CRFinal.TryShowResults(score, best, newBest)) return;   // FINAL UI: the new animated card takes over (Tools > Polish > Final UI)
        gameObject.SetActive(true);
        Hook();
        if (bestValue != null) bestValue.text = best.ToString();
        if (newBestRibbon != null) newBestRibbon.SetActive(newBest);
        StopAllCoroutines();
        StartCoroutine(Reveal(score));
    }

    private static float BackOut(float x)
    {
        const float c1 = 1.70158f, c3 = c1 + 1f;
        x = Mathf.Clamp01(x) - 1f;
        return 1f + c3 * x * x * x + c1 * x * x;
    }

    private IEnumerator Reveal(int score)
    {
        foreach (var r in popIn) if (r != null) r.localScale = Vector3.zero;
        if (card != null) card.localScale = Vector3.one * 0.6f;
        if (scoreValue != null) scoreValue.text = "0";
        SfxPlayer.Play(ProceduralSfx.Pop, 0.6f);

        float total = cardDuration + stagger * popIn.Length + 0.35f;
        float t = 0f;
        while (t < total + countUpTime)
        {
            t += Time.unscaledDeltaTime;
            if (shade != null)
            {
                var c = shade.color;
                c.a = shadeAlpha * Mathf.Clamp01(t / 0.25f);
                shade.color = c;
            }
            if (card != null) card.localScale = Vector3.one * Mathf.LerpUnclamped(0.6f, 1f, BackOut(t / cardDuration));
            for (int i = 0; i < popIn.Length; i++)
            {
                if (popIn[i] == null) continue;
                float local = (t - cardDuration * 0.6f - i * stagger) / 0.3f;
                popIn[i].localScale = Vector3.one * (local <= 0f ? 0f : BackOut(local));
            }
            if (scoreValue != null)
            {
                float k = Mathf.Clamp01((t - cardDuration) / countUpTime);
                scoreValue.text = Mathf.RoundToInt(score * k).ToString();
            }
            yield return null;
        }
        foreach (var r in popIn) if (r != null) r.localScale = Vector3.one;
        if (card != null) card.localScale = Vector3.one;
        if (scoreValue != null) scoreValue.text = score.ToString();
    }
}
