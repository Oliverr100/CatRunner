using UnityEngine;

/// <summary>
/// POLISH (UI): makes a UI element float gently up and down (title, coins). Unscaled time.
/// </summary>
public class UiFloat : MonoBehaviour
{
    public float height = 8f;
    public float speed = 2f;
    public float phase = 0f;

    private RectTransform rt;
    private Vector2 basePos;

    private void Awake()
    {
        rt = (RectTransform)transform;
        basePos = rt.anchoredPosition;
    }

    private void Update()
    {
        rt.anchoredPosition = basePos + Vector2.up * (Mathf.Sin(Time.unscaledTime * speed + phase) * height);
    }
}
