using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// FINAL UI (Cat Runner): small helpers that build the cute pixel UI from code, in the same style as the
/// "new UI" (CatUIFree kit, Jersey 15 font, 1920x1080 reference, one kit pixel = 6 UI pixels on panels).
/// </summary>
public static class CRUI
{
    public static readonly Color Brown = Rgb(110, 78, 64);
    public static readonly Color Dark = Rgb(74, 50, 40);
    public static readonly Color Cream = Rgb(255, 246, 240);
    public static readonly Color PinkLine = Rgb(132, 105, 96);
    public static readonly Color Gold = Rgb(255, 209, 92);
    public static readonly Color LightGold = Rgb(255, 225, 168);
    public static readonly Color StampRed = Rgb(192, 112, 90);
    public static readonly Color BarFill = Rgb(255, 180, 154);
    public static readonly Color BarDark = Rgb(229, 142, 119);
    public static readonly Color PipOff = Rgb(110, 78, 64, 90);

    public static Color Rgb(int r, int g, int b, int a = 255) => new Color(r / 255f, g / 255f, b / 255f, a / 255f);

    private static CRFinalKit K => CRFinal.Kit;

    public static Canvas Canvas(string name, int order)
    {
        var go = new GameObject(name, typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        go.layer = LayerMask.NameToLayer("UI");
        var c = go.GetComponent<Canvas>();
        c.renderMode = RenderMode.ScreenSpaceOverlay;
        c.sortingOrder = order;
        var cs = go.GetComponent<CanvasScaler>();
        cs.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        cs.referenceResolution = new Vector2(1920f, 1080f);
        cs.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
        cs.matchWidthOrHeight = 0.5f;
        return c;
    }

    public static RectTransform Node(string name, Transform parent)
    {
        var go = new GameObject(name, typeof(RectTransform));
        go.layer = LayerMask.NameToLayer("UI");
        var rt = (RectTransform)go.transform;
        rt.SetParent(parent, false);
        return rt;
    }

    public static RectTransform Place(RectTransform rt, Vector2 anchor, Vector2 pivot, Vector2 pos, Vector2 size)
    {
        rt.anchorMin = rt.anchorMax = anchor;
        rt.pivot = pivot;
        rt.anchoredPosition = pos;
        rt.sizeDelta = size;
        return rt;
    }

    /// <summary>Centre-anchored placement (the most common case).</summary>
    public static RectTransform At(RectTransform rt, Vector2 pos, Vector2 size) =>
        Place(rt, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), pos, size);

    /// <summary>Top-left anchored placement inside a card (y goes down).</summary>
    public static RectTransform TopLeft(RectTransform rt, Vector2 pos, Vector2 size) =>
        Place(rt, new Vector2(0f, 1f), new Vector2(0f, 1f), pos, size);

    /// <summary>Top-centre anchored placement inside a card (y goes down), pivot in the middle.</summary>
    public static RectTransform TopMid(RectTransform rt, Vector2 pos, Vector2 size) =>
        Place(rt, new Vector2(0.5f, 1f), new Vector2(0.5f, 0.5f), pos, size);

    public static RectTransform Stretch(RectTransform rt)
    {
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = rt.offsetMax = Vector2.zero;
        return rt;
    }

    public static Image Img(RectTransform rt, Sprite s, bool raycast = false)
    {
        var img = rt.gameObject.AddComponent<Image>();
        img.sprite = s;
        img.preserveAspect = true;
        img.raycastTarget = raycast;
        return img;
    }

    /// <summary>9-sliced kit panel. px = UI pixels per kit pixel (6 like the new UI, smaller for little parts).</summary>
    public static Image Panel(RectTransform rt, Sprite s, float px = 6f, bool raycast = false)
    {
        var img = rt.gameObject.AddComponent<Image>();
        img.sprite = s;
        img.type = Image.Type.Sliced;
        img.pixelsPerUnitMultiplier = 1f / px;
        img.raycastTarget = raycast;
        return img;
    }

    public static Image Solid(RectTransform rt, Color c, bool raycast = false)
    {
        var img = rt.gameObject.AddComponent<Image>();
        img.sprite = K != null ? K.white : null;
        img.color = c;
        img.raycastTarget = raycast;
        return img;
    }

    /// <summary>Text in the pixel font. outline = cream text with the dark outline material.</summary>
    public static TextMeshProUGUI Text(RectTransform rt, string text, float size, Color color,
                                       TextAlignmentOptions align = TextAlignmentOptions.Center, bool outline = false)
    {
        var t = rt.gameObject.AddComponent<TextMeshProUGUI>();
        t.font = K.font;
        if (outline && K.outline != null) t.fontSharedMaterial = K.outline;
        t.text = text;
        t.fontSize = size;
        t.color = color;
        t.alignment = align;
        t.enableWordWrapping = false;
        t.overflowMode = TextOverflowModes.Overflow;
        t.raycastTarget = false;
        return t;
    }

    public static Vector2 IconSize(Sprite s, float px) => s == null ? Vector2.one * 64f : new Vector2(s.rect.width * px, s.rect.height * px);

    /// <summary>A kit button (panel + icon + label), like the menu buttons of the new UI.</summary>
    public static Button Button(Transform parent, string name, Sprite panel, Sprite icon, string label,
                                Vector2 size, float fontSize, Action onClick, float iconPx = 5f)
    {
        var rt = Node(name, parent);
        rt.sizeDelta = size;
        var img = Panel(rt, panel, 6f, true);
        var btn = rt.gameObject.AddComponent<Button>();
        btn.targetGraphic = img;
        var colors = btn.colors;
        colors.normalColor = Color.white;
        colors.highlightedColor = Color.white;
        colors.selectedColor = Color.white;
        colors.pressedColor = new Color(0.9f, 0.9f, 0.9f, 1f);
        colors.fadeDuration = 0.08f;
        btn.colors = colors;
        var nav = btn.navigation;
        nav.mode = Navigation.Mode.None;
        btn.navigation = nav;
        var sfx = rt.gameObject.AddComponent<UiButtonSfx>();
        sfx.animateScale = true;
        var le = rt.gameObject.AddComponent<LayoutElement>();
        le.preferredWidth = size.x;
        le.preferredHeight = size.y;

        float iconW = 0f;
        if (icon != null)
        {
            Vector2 isz = IconSize(icon, iconPx);
            float maxH = size.y - 30f;
            if (isz.y > maxH) isz *= maxH / isz.y;
            iconW = isz.x;
            var ic = Place(Node("Icon", rt), new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(24f, 5f), isz);
            Img(ic, icon);
        }

        var lb = Stretch(Node("Label", rt));
        lb.offsetMin = new Vector2(24f + iconW, 12f);
        lb.offsetMax = new Vector2(-14f, 0f);
        Text(lb, label, fontSize, Brown);

        if (onClick != null) btn.onClick.AddListener(() => onClick());
        return btn;
    }

    /// <summary>A keyboard key cap ("SPACE", "A" ...).</summary>
    public static RectTransform Key(Transform parent, string key, float height = 58f, float fontSize = 40f)
    {
        var rt = Node("Key " + key, parent);
        var t = Text(Stretch(Node("Text", rt)), key, fontSize, Brown);
        t.rectTransform.offsetMin = new Vector2(0f, 6f);
        Vector2 pref = t.GetPreferredValues(key);
        float w = Mathf.Max(height, pref.x + 30f);
        rt.sizeDelta = new Vector2(w, height);
        Panel(rt, K.panelCream, 3f);
        var le = rt.gameObject.AddComponent<LayoutElement>();
        le.preferredWidth = w;
        le.preferredHeight = height;
        return rt;
    }

    /// <summary>A label in a key row (cream with dark outline, or brown on a light card).</summary>
    public static RectTransform RowLabel(Transform parent, string text, float fontSize, bool onCard)
    {
        var rt = Node("Label " + text, parent);
        var t = Text(Stretch(rt), text, fontSize, onCard ? Brown : Cream, TextAlignmentOptions.Center, !onCard);
        Vector2 pref = t.GetPreferredValues(text);
        var le = rt.gameObject.AddComponent<LayoutElement>();
        le.preferredWidth = pref.x + 8f;
        le.preferredHeight = fontSize;
        return rt;
    }

    /// <summary>
    /// A centred row of key caps and labels. Items starting with '#' are keys, "|" is a wider gap,
    /// everything else is a label. Example: Row(parent, "#A", "#D", "MOVE", "|", "#SPACE", "JUMP").
    /// </summary>
    public static RectTransform KeyRow(Transform parent, Vector2 pos, float fontSize, bool onCard, params string[] items)
    {
        var row = At(Node("Key Row", parent), pos, new Vector2(1800f, 64f));
        var h = row.gameObject.AddComponent<HorizontalLayoutGroup>();
        h.childAlignment = TextAnchor.MiddleCenter;
        h.spacing = 8f;
        h.childControlWidth = h.childControlHeight = true;
        h.childForceExpandWidth = h.childForceExpandHeight = false;
        foreach (var it in items)
        {
            if (it == "|")
            {
                var gap = Node("Gap", row).gameObject.AddComponent<LayoutElement>();
                gap.preferredWidth = 30f;
            }
            else if (it.StartsWith("#")) Key(row, it.Substring(1), fontSize * 1.45f, fontSize);
            else RowLabel(row, it, fontSize, onCard);
        }
        return row;
    }

    // ------------------------------------------------------------------ easing

    public static float BackOut(float x)
    {
        const float c1 = 1.70158f, c3 = c1 + 1f;
        x = Mathf.Clamp01(x) - 1f;
        return 1f + c3 * x * x * x + c1 * x * x;
    }

    public static float EaseOut(float x)
    {
        x = Mathf.Clamp01(x);
        return 1f - (1f - x) * (1f - x) * (1f - x);
    }

    public static CanvasGroup Group(Component c)
    {
        var g = c.GetComponent<CanvasGroup>();
        if (g == null) g = c.gameObject.AddComponent<CanvasGroup>();
        return g;
    }
}
