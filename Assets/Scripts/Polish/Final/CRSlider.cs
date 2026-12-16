using System;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;

/// <summary>
/// FINAL UI (Cat Runner): a pixel slider (beige track, pink fill, paw knob). Click or drag on it.
/// </summary>
public class CRSlider : MonoBehaviour, IPointerDownHandler, IDragHandler, IPointerUpHandler
{
    public RectTransform track;
    public RectTransform fill;
    public RectTransform knob;
    public TextMeshProUGUI valueText;
    public Action<float> onChanged;
    public Action onReleased;

    public float Value { get; private set; }

    public void Set(float v, bool notify)
    {
        Value = Mathf.Clamp01(v);
        if (fill != null) fill.anchorMax = new Vector2(Value, 1f);
        if (knob != null) knob.anchorMin = knob.anchorMax = new Vector2(Value, 0.5f);
        if (valueText != null) valueText.text = Mathf.RoundToInt(Value * 100f) + "%";
        if (notify) onChanged?.Invoke(Value);
    }

    private void FromPointer(PointerEventData e)
    {
        if (track == null) return;
        if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(track, e.position, e.pressEventCamera, out Vector2 local)) return;
        Rect r = track.rect;
        float v = Mathf.InverseLerp(r.xMin + 6f, r.xMax - 6f, local.x);
        v = Mathf.Round(v * 20f) / 20f;   // steps of 5 %
        if (!Mathf.Approximately(v, Value)) Set(v, true);
    }

    public void OnPointerDown(PointerEventData e) { FromPointer(e); }
    public void OnDrag(PointerEventData e) { FromPointer(e); }
    public void OnPointerUp(PointerEventData e) { onReleased?.Invoke(); }
}
