using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// POLISH (UI): plays a list of sprites on a UI Image, like a tiny animation (the running cat on the
/// main menu, the cat in the box wagging its tail). Runs on unscaled time, so it also plays when paused.
/// </summary>
[RequireComponent(typeof(Image))]
public class UiFlipbook : MonoBehaviour
{
    public Sprite[] frames;
    public float fps = 10f;

    private Image image;
    private float t;

    private void Awake() { image = GetComponent<Image>(); }

    private void Update()
    {
        if (frames == null || frames.Length == 0) return;
        t += Time.unscaledDeltaTime;
        Sprite s = frames[(int)(t * fps) % frames.Length];
        if (image.sprite != s) image.sprite = s;
    }
}
