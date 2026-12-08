using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// POLISH (UI): fills its rectangle with copies of a picture that tiles left-to-right and scrolls it
/// slowly, so the main-menu sky drifts like the in-game sky. Unscaled time.
/// </summary>
[RequireComponent(typeof(RectTransform))]
public class UiScrollStrip : MonoBehaviour
{
    public Sprite sprite;
    [Tooltip("Pixels per second (reference resolution) the picture moves to the left.")]
    public float speed = 18f;
    public Color color = Color.white;

    private RectTransform[] tiles;
    private float tileWidth, offset;

    private void Update()
    {
        var rt = (RectTransform)transform;
        if (tiles == null)
        {
            if (sprite == null || rt.rect.height <= 0f) return;
            tileWidth = rt.rect.height * sprite.rect.width / sprite.rect.height;
            int count = Mathf.CeilToInt(rt.rect.width / tileWidth) + 2;
            tiles = new RectTransform[count];
            for (int i = 0; i < count; i++)
            {
                var go = new GameObject(sprite.name + " " + i, typeof(RectTransform), typeof(Image));
                var t = (RectTransform)go.transform;
                t.SetParent(transform, false);
                t.anchorMin = t.anchorMax = new Vector2(0f, 0.5f);
                t.pivot = new Vector2(0f, 0.5f);
                t.sizeDelta = new Vector2(tileWidth + 1f, rt.rect.height);   // +1 hides seams
                var img = go.GetComponent<Image>();
                img.sprite = sprite;
                img.color = color;
                img.raycastTarget = false;
                tiles[i] = t;
            }
        }
        offset = Mathf.Repeat(offset + speed * Time.unscaledDeltaTime, tileWidth);
        for (int i = 0; i < tiles.Length; i++) tiles[i].anchoredPosition = new Vector2(i * tileWidth - offset, 0f);
    }
}
